-- =============================================================================
-- AyNesil :: V72 — Paket süresi doluyor hatırlatması
-- =============================================================================
-- V68/V70 hatırlatma kalıbı (PackageExpiryReminderJob, Hangfire, 15 dk'da bir). İş kurum bağlamı olmadan bu dar
-- SECURITY DEFINER fonksiyondan okur, bildirimi her kurumun kendi bağlamında SendNotificationCommand ile yazar.
-- Tekillik V68'deki uq_notification_dedupe_key indeksiyle korunur.
--
-- finance.due_package_expiry_reminders(p_now, p_lookback): yalnızca okur. Satır başına bir alıcı:
--   - kurum aktif ve etkin 'package_expiring' tetikleyicisi var (kurum satırı platform varsayılanını ezer;
--     durdurulmuş kurum satırı varsayılanı da kapatır) ve tetikleyicinin şablonu tanımlı;
--   - paket 'active', silinmemiş, expires_on tanımlı; paketin bitiş anı expires_on gününün sonu (kurumun saat
--     diliminde) ve henüz gelmemiş; hatırlatma anı (bitiş + offset_minutes, ör. -10080 = 7 gün önce)
--     (p_now - p_lookback, p_now] aralığında;
--   - alıcılar: öğrencinin portal erişimi açık (iptal edilmemiş) ve finans görme izni (can_view_finance) olan,
--     hesabı bağlı velileri — portalın finans ekranıyla aynı kural; hesap aktif ve silinmemiş;
--   - aynı tekillik anahtarıyla (paket + bitiş günü) bu alıcıya daha önce bildirim yazılmamış.
-- Öğrenci adı, paket adı, bitiş günü ve kalan kredi (credit_ledger toplamı) şablon değişkenleri için döner.
--
-- Idempotent: CREATE OR REPLACE.
-- =============================================================================

create or replace function finance.due_package_expiry_reminders(p_now timestamptz, p_lookback interval)
returns table (
  corporation_id    uuid,
  package_id        uuid,
  expires_at        timestamptz,
  expires_on        date,
  recipient_user_id uuid,
  student_name      text,
  package_name      text,
  remaining_credits numeric,
  dedupe_key        text
)
language sql
stable
security definer
set search_path = ''
as $$
  with trig as (
    select distinct on (c.id)
           c.id as corporation_id, c.timezone, t.offset_minutes, t.is_active, t.template_id
      from core.corporation c
      join core.notification_trigger_config t
        on t.trigger_code = 'package_expiring'
       and (t.corporation_id = c.id or t.corporation_id is null)
     where c.status = 'active' and c.deleted_at is null
     order by c.id, t.corporation_id nulls last
  ),
  pkg as (
    select sp.corporation_id, sp.id as package_id, sp.student_id, sp.expires_on, sp.package_definition_id,
           ((sp.expires_on + 1)::timestamp at time zone coalesce(nullif(trig.timezone, ''), 'Europe/Istanbul')) as expires_at,
           trig.offset_minutes
      from trig
      join finance.student_package sp on sp.corporation_id = trig.corporation_id
     where trig.is_active
       and trig.template_id is not null
       and sp.status = 'active'
       and sp.deleted_at is null
       and sp.expires_on is not null
  ),
  due as (
    select p.*, 'package_expiring:' || p.package_id || ':' || p.expires_on as dedupe_key
      from pkg p
     where p.expires_at > p_now
       and p.expires_at + make_interval(mins => p.offset_minutes) <= p_now
       and p.expires_at + make_interval(mins => p.offset_minutes) > p_now - p_lookback
  )
  select d.corporation_id, d.package_id, d.expires_at, d.expires_on, g.user_id,
         st.first_name || ' ' || st.last_name,
         pd.name,
         coalesce((select sum(l.delta) from finance.credit_ledger l where l.student_package_id = d.package_id), 0),
         d.dedupe_key
    from due d
    join students.student st on st.id = d.student_id and st.deleted_at is null
    join students.guardian_portal_access a
      on a.student_id = st.id and a.corporation_id = d.corporation_id
     and a.revoked_at is null and a.can_view_finance
    join students.guardian g on g.id = a.guardian_id and g.deleted_at is null and g.user_id is not null
    join iam.user_account u
      on u.id = g.user_id and u.corporation_id = d.corporation_id
     and u.status = 'active' and u.deleted_at is null
    left join finance.package_definition pd on pd.id = d.package_definition_id
   where not exists (
           select 1 from core.notification n
            where n.corporation_id = d.corporation_id
              and n.recipient_user_id = g.user_id
              and n.payload ->> 'dedupe_key' = d.dedupe_key)
$$;

comment on function finance.due_package_expiry_reminders(timestamptz, interval) is
  'SECURITY DEFINER (V72): PackageExpiryReminderJob için süresi dolmak üzere olan paketlerin, henüz yazılmamış '
  'hatırlatmaları (kurum, paket, alıcı veli, öğrenci ve paket adı, bitiş, kalan kredi, tekillik anahtarı). Yalnızca okur.';

revoke all on function finance.due_package_expiry_reminders(timestamptz, interval) from public;
grant execute on function finance.due_package_expiry_reminders(timestamptz, interval) to aynesil_app;
