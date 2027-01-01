-- 005_phase7_ai_indexes.sql
-- Non-destructive script for Synora Phase 7 AI Productivity Integration:
--   Add targeted indexes for listing a user's conversations by most recent activity
--   and retrieving conversation messages in chronological order.

BEGIN;

CREATE INDEX IF NOT EXISTS idx_ai_conversation_user_updated
    ON public.ai_conversation (user_id, updated_at DESC);

CREATE INDEX IF NOT EXISTS idx_ai_message_conversation_created
    ON public.ai_message (conversation_id, created_at, message_id);

COMMIT;
