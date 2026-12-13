-- =============================================================================
-- AyNesil :: V73 — Değerlendirme hatırlatması
-- =============================================================================
-- V68/V70/V72 hatırlatma kalıbı (AssessmentReminderJob, Hangfire, 15 dk'da bir). İş kurum bağlamı olmadan bu dar
-- SECURITY DEFINER fonksiyondan okur, bildirimi her kurumun kendi bağlamında SendNotificationCommand ile yazar.
-- Tekillik V68'deki uq_notification_dedupe_key indeksiyle korunur.
--
-- assessment.due_assessment_reminders(p_now, p_lookback): yalnızca okur. Satır başına bir alıcı:
--   - kurum aktif ve etkin 'assessment_reminder' tetikleyicisi var (kurum satırı platform varsayılanını ezer;
--     durdurulmuş kurum satırı varsayılanı da kapatır) ve tetikleyicinin şablonu tanımlı;
--   - değerlendirme 'planned', silinmemiş, saati belli ve henüz başlamamış; hatırlatma anı
--     (scheduled_at + offset_minutes) (p_now - p_lookback, p_now] aralığında;
--   - alıcılar: değerlendirmeyi yapacak eğitmen (hesabı bağlıysa) + öğrenciyse portal erişimi açık
--     (iptal edilmemiş, can_view_sessions — randevu olarak seanslarla aynı izin) ve hesabı bağlı velileri;
--     aday (lead) değerlendirmesinde yalnızca eğitmen (adayın hesabı yoktur); hesap aktif ve silinmemiş;
--   - aynı tekillik anahtarıyla bu alıcıya daha önce bildirim yazılmamış.
-- Bakım ekibi kuralını (assessment_session, student_guardian) yalnızca bu sorgu için aşar. Değerlendirilen kişinin
-- adı (öğrenci adı; adayda çocuk adı ya da iletişim adı) ve değerlendirme şablonunun adı (kurumun varsayılan
-- dilinde) dışında veri döndürmez; puan, yanıt, rapor yok.
--
-- Idempotent: CREATE OR REPLACE.
-- =============================================================================

create or replace function assessment.due_assessment_reminders(p_now timestamptz, p_lookback interval)
returns table (
  corporation_id    uuid,
  assessment_id     uuid,
  starts_at         timestamptz,
  recipient_user_id uuid,
  subject_name      text,
  assessment_name   text,
  dedupe_key        text
)
language sql
stable
security definer
set search_path = ''
as $$
  with trig as (
    select distinct on (c.id)
           c.id as corporation_id, c.default_locale, t.offset_minutes, t.is_active, t.template_id
      from core.corporation c
      join core.notification_trigger_config t
        on t.trigger_code = 'assessment_reminder'
       and (t.corporation_id = c.id or t.corporation_id is null)
     where c.status = 'active' and c.deleted_at is null
     order by c.id, t.corporation_id nulls last
  ),
  due as (
    select a.corporation_id, a.id as assessment_id, a.scheduled_at as starts_at, a.student_id, a.assessor_id,
           coalesce(st.first_name || ' ' || st.last_name, nullif(l.child_name, ''), l.contact_name) as subject_name,
           coalesce(
             (select tr.name from assessment.assessment_template_translation tr
               where tr.template_id = a.template_id and tr.locale = trig.default_locale),
             (select tr.name from assessment.assessment_template_translation tr
               where tr.template_id = a.template_id and tr.locale = 'tr'),
             tpl.name) as assessment_name,
           'assessment_reminder:' || a.id || ':' || extract(epoch from a.scheduled_at)::bigint as dedupe_key
      from trig
      join assessment.assessment_session a on a.corporation_id = trig.corporation_id
      join assessment.assessment_template tpl on tpl.id = a.template_id
      left join students.student st on st.id = a.student_id and st.deleted_at is null
      left join crm.lead l on l.id = a.lead_id
     where trig.is_active
       and trig.template_id is not null
       and a.status = 'planned'
       and a.deleted_at is null
       and a.scheduled_at is not null
       and a.scheduled_at > p_now
       and a.scheduled_at + make_interval(mins => trig.offset_minutes) <= p_now
       and a.scheduled_at + make_interval(mins => trig.offset_minutes) > p_now - p_lookback
  ),
  recipients as (
    -- Değerlendirmeyi yapacak eğitmen
    select d.*, e.user_id
      from due d
      join educators.educator e on e.id = d.assessor_id and e.deleted_at is null and e.user_id is not null
    union
    -- Öğrencinin velileri (aday değerlendirmesinde student_id boş → satır yok)
    select d.*, g.user_id
      from due d
      join students.guardian_portal_access pa
        on pa.student_id = d.student_id and pa.corporation_id = d.corporation_id
       and pa.revoked_at is null and pa.can_view_sessions
      join students.guardian g on g.id = pa.guardian_id and g.deleted_at is null and g.user_id is not null
  )
  select r.corporation_id, r.assessment_id, r.starts_at, r.user_id, r.subject_name, r.assessment_name, r.dedupe_key
    from recipients r
    join iam.user_account u
      on u.id = r.user_id and u.corporation_id = r.corporation_id
     and u.status = 'active' and u.deleted_at is null
   where not exists (
           select 1 from core.notification n
            where n.corporation_id = r.corporation_id
              and n.recipient_user_id = r.user_id
              and n.payload ->> 'dedupe_key' = r.dedupe_key)
$$;

comment on function assessment.due_assessment_reminders(timestamptz, interval) is
  'SECURITY DEFINER (V73): AssessmentReminderJob için zamanı gelen, henüz yazılmamış değerlendirme hatırlatmaları '
  '(kurum, değerlendirme, alıcı kullanıcı, değerlendirilen adı, değerlendirme adı, tekillik anahtarı). Yalnızca okur.';

revoke all on function assessment.due_assessment_reminders(timestamptz, interval) from public;
grant execute on function assessment.due_assessment_reminders(timestamptz, interval) to aynesil_app;
