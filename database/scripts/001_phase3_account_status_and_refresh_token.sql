-- 001_phase3_account_status_and_refresh_token.sql
-- Non-destructive migration script for Synora Phase 3 Authentication & Authorization.
-- Safe to review and run against SYNORA_db (PostgreSQL 19).

BEGIN;

-- 1. Extend users.account_status CHECK constraint to allow:
--    4 = PendingApproval, 5 = Rejected
ALTER TABLE public.users
    DROP CONSTRAINT IF EXISTS users_account_status_check;

ALTER TABLE public.users
    ADD CONSTRAINT users_account_status_check
    CHECK (account_status = ANY (ARRAY[1, 2, 3, 4, 5]));

-- Document the new restricted values in lookup_restricted_values
INSERT INTO public.lookup_restricted_values (category, value, label)
VALUES
    ('account_status', 4, 'PendingApproval'),
    ('account_status', 5, 'Rejected')
ON CONFLICT (category, value) DO NOTHING;

-- 2. Create DB-backed refresh_token table (stores SHA-256 hash only, never raw token)
CREATE TABLE IF NOT EXISTS public.refresh_token (
    refresh_token_id bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    user_id bigint NOT NULL,
    token_hash text NOT NULL,
    expires_at timestamp without time zone NOT NULL,
    created_at timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    revoked_at timestamp without time zone,
    replaced_by_token_hash text,
    CONSTRAINT refresh_token_pkey PRIMARY KEY (refresh_token_id),
    CONSTRAINT uq_refresh_token_hash UNIQUE (token_hash),
    CONSTRAINT fk_refresh_token_user FOREIGN KEY (user_id) REFERENCES public.users(user_id)
);

CREATE INDEX IF NOT EXISTS idx_refresh_token_user_id
    ON public.refresh_token (user_id);

COMMIT;
