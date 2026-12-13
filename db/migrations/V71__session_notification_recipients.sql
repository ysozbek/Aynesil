-- =============================================================================
-- AyNesil :: V71 — Seans olay bildirimlerinin alıcıları (seans iptali)
-- =============================================================================
-- Seans iptal edildiğinde (Session.Cancel → SessionStatusChangedEvent) velilere ve eğitmenlere bildirim gider
-- (SessionCancelledNotificationHandler). Bildirim, iptali yapan kullanıcının isteğinde yazılır; bakım ekibi
-- kuralı (students.student_guardian) açık bir kurumda o kullanıcı seanstaki öğrencinin velilerini göremeyebilir.
-- Alıcılar bu yüzden dar bir SECURITY DEFINER fonksiyondan okunur.
--
-- scheduling.session_notification_recipients(p_session_id): yalnızca okur ve YALNIZCA oturumun kendi kurumundaki
-- (core.current_corporation_id()) seansa bakar; başka kurumun seans kimliği verilirse boş döner. Satır başına bir
-- alıcı: seanstaki öğrencilerin portal erişimi açık (iptal edilmemiş, can_view_sessions) ve hesabı bağlı velileri
-- + seansın hesabı bağlı eğitmenleri; hesap aktif ve silinmemiş. Alıcı kurallarını V68'deki hatırlatma
-- fonksiyonuyla aynı tutar. Öğrenci adları (veliye kendi çocukları, eğitmene tüm katılımcılar), seansın
-- başlangıcı ve iptal gerekçesi şablon değişkenleri için döner.
--
-- Idempotent: CREATE OR REPLACE.
-- =============================================================================

create or replace function scheduling.session_notification_recipients(p_session_id uuid)
returns table (
  recipient_user_id uuid,
  student_names     text,
  starts_at         timestamptz,
  cancel_reason     text
)
language sql
stable
security definer
set search_path = ''
as $$
  with s as (
    select id, corporation_id, starts_at, cancel_reason
      from scheduling.session
     where id = p_session_id
       and corporation_id = core.current_corporation_id()
       and deleted_at is null
  ),
  recipients as (
    select g.user_id, st.first_name || ' ' || st.last_name as student_name
      from s
      join scheduling.session_participant sp on sp.session_id = s.id and sp.corporation_id = s.corporation_id
      join students.student st on st.id = sp.student_id and st.deleted_at is null
      join students.guardian_portal_access a
        on a.student_id = st.id and a.corporation_id = s.corporation_id
       and a.revoked_at is null and a.can_view_sessions
      join students.guardian g on g.id = a.guardian_id and g.deleted_at is null and g.user_id is not null
    union all
    select e.user_id, st.first_name || ' ' || st.last_name
      from s
      join scheduling.session_educator se on se.session_id = s.id and se.corporation_id = s.corporation_id
      join educators.educator e on e.id = se.educator_id and e.deleted_at is null and e.user_id is not null
      left join scheduling.session_participant sp on sp.session_id = s.id and sp.corporation_id = s.corporation_id
      left join students.student st on st.id = sp.student_id and st.deleted_at is null
  )
  select r.user_id,
         string_agg(distinct r.student_name, ', ' order by r.student_name),
         (select starts_at from s),
         (select cancel_reason from s)
    from recipients r
    join iam.user_account u
      on u.id = r.user_id and u.corporation_id = core.current_corporation_id()
     and u.status = 'active' and u.deleted_at is null
   group by r.user_id
$$;

comment on function scheduling.session_notification_recipients(uuid) is
  'SECURITY DEFINER (V71): seans olay bildirimlerinin (iptal) alıcıları — portal erişimli veliler ve eğitmenler. '
  'Yalnızca oturumun kendi kurumundaki seansa bakar; yalnızca okur.';

revoke all on function scheduling.session_notification_recipients(uuid) from public;
grant execute on function scheduling.session_notification_recipients(uuid) to aynesil_app;
