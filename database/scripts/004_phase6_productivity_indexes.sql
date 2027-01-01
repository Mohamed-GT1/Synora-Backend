-- 004_phase6_productivity_indexes.sql
-- Non-destructive script for Synora Phase 6 Productivity System:
--   Add targeted indexes for reminder worker polling, notification inbox queries,
--   and student task filtering/upcoming/overdue queries.

BEGIN;

-- Partial index for the background reminder worker (FOR UPDATE SKIP LOCKED)
-- Only indexes Scheduled (1) reminders, keeping the index small and fast.
CREATE INDEX IF NOT EXISTS idx_reminder_due_scheduled
    ON public.reminder (reminder_datetime, reminder_id)
    WHERE reminder_status = 1;

-- Composite index for user notification inbox, unread filtering, and unread counts
CREATE INDEX IF NOT EXISTS idx_notification_user_read_created
    ON public.notification (user_id, is_read, created_at DESC);

-- Composite index for student task filtering, upcoming, and overdue queries
CREATE INDEX IF NOT EXISTS idx_task_student_status_due
    ON public.task (student_id, status, due_date);

COMMIT;
