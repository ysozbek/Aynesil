-- =============================================================================
-- AyNesil :: V70 — Toplantı hatırlatma işi: zamanı gelen toplantı hatırlatmaları
-- =============================================================================
-- V68'deki seans hatırlatmasıyla aynı kalıp (MeetingReminderJob, Hangfire, 15 dk'da bir). İş HTTP isteği
-- dışında çalışır, kurum bağlamı yoktur; zamanı gelen hatırlatmaları bu dar SECURITY DEFINER fonksiyondan
-- okur, bildirimi her kurumun kendi bağlamında SendNotificationCommand ile yazar (RLS, şablon, tercihler).
-- Tekillik V68'deki uq_notification_dedupe_key indeksiyle korunur.
--
-- ops.due_meeting_reminders(p_now, p_lookback): yalnızca okur. Döndürdüğü satır, bir alıcıya gönderilecek
-- bir toplantı hatırlatmasıdır:
--   - kurum aktif ve etkin 'meeting_reminder' tetikleyicisi var (kurum satırı platform varsayılanını ezer;
--     pasif kurum satırı varsayılanı da kapatır) ve tetikleyicinin şablonu tanımlı;
--   - toplantı 'scheduled', silinmemiş, saati belli ve henüz başlamamış; hatırlatma anı
--     (scheduled_at + offset_minutes) (p_now - p_lookback, p_now] aralığında;
--   - alıcılar: düzenleyen kullanıcı, 'user' katılımcılar ve hesabı bağlı 'guardian' katılımcılar
--     (veli toplantıya doğrudan davetlidir; portal izni aranmaz); katılmadı ('absent') işaretliler hariç;
--     'lead' / 'external' katılımcıların hesabı yoktur; hesap aktif ve silinmemiş;
--   - aynı tekillik anahtarıyla bu alıcıya daha önce bildirim yazılmamış.
-- Toplantı başlığı ve yeri (yoksa oda adı) şablon değişkenleri için döner; başka veri döndürmez.
--
-- Idempotent: CREATE OR REPLACE.
-- =============================================================================

create or replace function ops.due_meeting_reminders(p_now timestamptz, p_lookback interval)
returns table (
  corporation_id    uuid,
  meeting_id        uuid,
  starts_at         timestamptz,
  recipient_user_id uuid,
  title             text,
  location          text,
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
        on t.trigger_code = 'meeting_reminder'
       and (t.corporation_id = c.id or t.corporation_id is null)
     where c.status = 'active' and c.deleted_at is null
     order by c.id, t.corporation_id nulls last
  ),
  due as (
    select m.corporation_id, m.id as meeting_id, m.scheduled_at as starts_at, m.organizer_id,
           m.title, coalesce(nullif(m.location, ''), r.name) as location,
           'meeting_reminder:' || m.id || ':' || extract(epoch from m.scheduled_at)::bigint as dedupe_key
      from trig
      join ops.meeting m on m.corporation_id = trig.corporation_id
      left join scheduling.room r on r.id = m.room_id
     where trig.is_active
       and trig.template_id is not null
       and m.status = 'scheduled'
       and m.deleted_at is null
       and m.scheduled_at is not null
       and m.scheduled_at > p_now
       and m.scheduled_at + make_interval(mins => trig.offset_minutes) <= p_now
       and m.scheduled_at + make_interval(mins => trig.offset_minutes) > p_now - p_lookback
  ),
  recipients as (
    select d.corporation_id, d.meeting_id, d.starts_at, d.title, d.location, d.dedupe_key,
           d.organizer_id as user_id
      from due d
     where d.organizer_id is not null
    union
    select d.corporation_id, d.meeting_id, d.starts_at, d.title, d.location, d.dedupe_key, p.user_id
      from due d
      join ops.meeting_participant p on p.meeting_id = d.meeting_id and p.corporation_id = d.corporation_id
     where p.participant_type = 'user' and p.user_id is not null
       and coalesce(p.attendance, 'invited') <> 'absent'
    union
    select d.corporation_id, d.meeting_id, d.starts_at, d.title, d.location, d.dedupe_key, g.user_id
      from due d
      join ops.meeting_participant p on p.meeting_id = d.meeting_id and p.corporation_id = d.corporation_id
      join students.guardian g on g.id = p.guardian_id and g.deleted_at is null and g.user_id is not null
     where p.participant_type = 'guardian'
       and coalesce(p.attendance, 'invited') <> 'absent'
  )
  select r.corporation_id, r.meeting_id, r.starts_at, r.user_id, r.title, r.location, r.dedupe_key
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

comment on function ops.due_meeting_reminders(timestamptz, interval) is
  'SECURITY DEFINER (V70): MeetingReminderJob için zamanı gelen, henüz yazılmamış toplantı hatırlatmaları '
  '(kurum, toplantı, alıcı kullanıcı, başlık, yer, tekillik anahtarı). Yalnızca okur.';

revoke all on function ops.due_meeting_reminders(timestamptz, interval) from public;
grant execute on function ops.due_meeting_reminders(timestamptz, interval) to aynesil_app;
