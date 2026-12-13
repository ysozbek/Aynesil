-- Manual rollback for V68 (session reminder job). Run as the owner role, then delete the V68 row from
-- flyway_schema_history. SessionReminderJob must be stopped first (it calls the function every 15 min).
drop function if exists scheduling.due_session_reminders(timestamptz, interval);
drop index if exists core.uq_notification_dedupe_key;
