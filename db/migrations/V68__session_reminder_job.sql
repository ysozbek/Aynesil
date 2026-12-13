-- =============================================================================
-- AyNesil :: V68 — Seans hatırlatma işi: zamanı gelen hatırlatmalar + bildirim tekilliği
-- =============================================================================
-- Arka plan işi (SessionReminderJob, Hangfire, 15 dk'da bir) HTTP isteği dışında çalışır: kurum bağlamı
-- yoktur, RLS sıfır satır döndürür ve core.corporation yalnızca kendi kurumunu gösterir. Bu yüzden iş,
-- zamanı gelen hatırlatmaları bu dar SECURITY DEFINER fonksiyonundan okur; bildirimi ise her kurum için
-- o kurumun bağlamında SendNotificationCommand ile yazar (RLS ve kullanıcı tercihleri geçerli).
--
-- 1) scheduling.due_session_reminders(p_now, p_lookback): yalnızca okur. Döndürdüğü satır, bir alıcıya
--    gönderilecek bir seans hatırlatmasıdır:
--      - kurum aktif ve etkin 'session_reminder' tetikleyicisi var (kurum satırı platform varsayılanını
--        ezer; pasif kurum satırı varsayılanı da kapatır) ve tetikleyicinin şablonu tanımlı;
--      - seans 'scheduled', silinmemiş, henüz başlamamış; hatırlatma anı (starts_at + offset_minutes)
--        (p_now - p_lookback, p_now] aralığında — kaçırılan çalışmalar geriye dönük telafi edilir;
--      - alıcılar: seanstaki öğrencilerin portal erişimi açık (iptal edilmemiş, can_view_sessions) ve
--        hesabı bağlı velileri + seansın hesabı bağlı eğitmenleri; hesap aktif ve silinmemiş;
--      - aynı tekillik anahtarıyla bu alıcıya daha önce bildirim yazılmamış.
--    Bakım ekibi kuralını (students.student_guardian) yalnızca bu sorgu için aşar: veli kendi çocuğunun,
--    eğitmen kendi seansının hatırlatmasını alır. Öğrenci adı dışında klinik veri döndürmez.
-- 2) uq_notification_dedupe_key: payload'daki 'dedupe_key' (alıcı + kurum başına) tekil. Anahtar seans
--    kimliği ile başlangıç zamanını içerir: saati değişen seans yeniden hatırlatılır, aynı hatırlatma
--    eşzamanlı çalışmada bile iki kez yazılmaz.
--
-- Idempotent: CREATE OR REPLACE / IF NOT EXISTS.
-- =============================================================================

create unique index if not exists uq_notification_dedupe_key
  on core.notification (corporation_id, recipient_user_id, (payload ->> 'dedupe_key'))
  where payload ? 'dedupe_key';

create or replace function scheduling.due_session_reminders(p_now timestamptz, p_lookback interval)
returns table (
  corporation_id    uuid,
  session_id        uuid,
  starts_at         timestamptz,
  recipient_user_id uuid,
  student_names     text,
  dedupe_key        text
)
language sql
stable
security definer
set search_path = ''
as $$
  with trig as (
    -- Kurum başına etkin kural: kurumun kendi satırı platform varsayılanından önce gelir.
    select distinct on (c.id)
           c.id as corporation_id, t.offset_minutes, t.is_active, t.template_id
      from core.corporation c
      join core.notification_trigger_config t
        on t.trigger_code = 'session_reminder'
       and (t.corporation_id = c.id or t.corporation_id is null)
     where c.status = 'active' and c.deleted_at is null
     order by c.id, t.corporation_id nulls last
  ),
  due as (
    select s.corporation_id, s.id as session_id, s.starts_at,
           'session_reminder:' || s.id || ':' || extract(epoch from s.starts_at)::bigint as dedupe_key
      from trig
      join scheduling.session s on s.corporation_id = trig.corporation_id
     where trig.is_active
       and trig.template_id is not null
       and s.status = 'scheduled'
       and s.deleted_at is null
       and s.starts_at > p_now
       and s.starts_at + make_interval(mins => trig.offset_minutes) <= p_now
       and s.starts_at + make_interval(mins => trig.offset_minutes) > p_now - p_lookback
  ),
  recipients as (
    -- Veliler: seanstaki kendi çocukları
    select d.corporation_id, d.session_id, d.starts_at, d.dedupe_key, g.user_id,
           st.first_name || ' ' || st.last_name as student_name
      from due d
      join scheduling.session_participant sp on sp.session_id = d.session_id and sp.corporation_id = d.corporation_id
      join students.student st on st.id = sp.student_id and st.deleted_at is null
      join students.guardian_portal_access a
        on a.student_id = st.id and a.corporation_id = d.corporation_id
       and a.revoked_at is null and a.can_view_sessions
      join students.guardian g on g.id = a.guardian_id and g.deleted_at is null and g.user_id is not null
    union all
    -- Eğitmenler: seanstaki tüm öğrenciler (öğrencisiz seansta ad boş)
    select d.corporation_id, d.session_id, d.starts_at, d.dedupe_key, e.user_id,
           st.first_name || ' ' || st.last_name
      from due d
      join scheduling.session_educator se on se.session_id = d.session_id and se.corporation_id = d.corporation_id
      join educators.educator e on e.id = se.educator_id and e.deleted_at is null and e.user_id is not null
      left join scheduling.session_participant sp on sp.session_id = d.session_id and sp.corporation_id = d.corporation_id
      left join students.student st on st.id = sp.student_id and st.deleted_at is null
  )
  select r.corporation_id, r.session_id, r.starts_at, r.user_id,
         string_agg(distinct r.student_name, ', ' order by r.student_name),
         r.dedupe_key
    from recipients r
    join iam.user_account u
      on u.id = r.user_id and u.corporation_id = r.corporation_id
     and u.status = 'active' and u.deleted_at is null
   where not exists (
           select 1 from core.notification n
            where n.corporation_id = r.corporation_id
              and n.recipient_user_id = r.user_id
              and n.payload ->> 'dedupe_key' = r.dedupe_key)
   group by r.corporation_id, r.session_id, r.starts_at, r.user_id, r.dedupe_key
$$;

comment on function scheduling.due_session_reminders(timestamptz, interval) is
  'SECURITY DEFINER (V68): SessionReminderJob için zamanı gelen, henüz yazılmamış seans hatırlatmaları '
  '(kurum, seans, alıcı kullanıcı, öğrenci adları, tekillik anahtarı). Yalnızca okur.';

revoke all on function scheduling.due_session_reminders(timestamptz, interval) from public;
grant execute on function scheduling.due_session_reminders(timestamptz, interval) to aynesil_app;
