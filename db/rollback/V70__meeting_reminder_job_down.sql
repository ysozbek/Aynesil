-- Manual rollback for V70 (meeting reminder job). Run as the owner role, then delete the V70 row from
-- flyway_schema_history. MeetingReminderJob must be stopped first (it calls the function every 15 min).
drop function if exists ops.due_meeting_reminders(timestamptz, interval);
