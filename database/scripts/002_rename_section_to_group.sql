-- 002_rename_section_to_group.sql
-- Non-destructive migration script for Synora:
--   Rename course_offering.section -> group_name (avoids SQL reserved keyword GROUP)
--   and rename uq_offering_course_term_section -> uq_offering_course_term_group.
--
-- Note: Existing single professor_id per group already supports:
--   - Multiple groups per course (unique on course_id, academic_year, semester, group_name)
--   - Different professors teaching different groups of the same course
--   - One professor teaching multiple courses and multiple groups

BEGIN;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'course_offering'
          AND column_name = 'section'
    ) THEN
        ALTER TABLE public.course_offering RENAME COLUMN section TO group_name;
    END IF;
END $$;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'uq_offering_course_term_section'
          AND connamespace = 'public'::regnamespace
    ) THEN
        ALTER TABLE public.course_offering
            RENAME CONSTRAINT uq_offering_course_term_section TO uq_offering_course_term_group;
    END IF;
END $$;

COMMIT;
