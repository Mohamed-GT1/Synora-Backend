-- 003_add_late_threshold_to_course_offering.sql
-- Non-destructive script for Synora Phase 5 Attendance Policy:
--   Add nullable late_threshold_minutes column to public.course_offering so each
--   professor/admin can configure a consistent lateness cutoff per group.

BEGIN;

ALTER TABLE public.course_offering
    ADD COLUMN IF NOT EXISTS late_threshold_minutes integer NULL;

ALTER TABLE public.course_offering
    DROP CONSTRAINT IF EXISTS chk_offering_late_threshold;

ALTER TABLE public.course_offering
    ADD CONSTRAINT chk_offering_late_threshold
    CHECK (late_threshold_minutes IS NULL OR (late_threshold_minutes >= 0 AND late_threshold_minutes <= 180));

COMMIT;
