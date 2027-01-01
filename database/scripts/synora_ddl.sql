
BEGIN;

-- =============================================
-- 1. USERS
-- =============================================

CREATE TABLE users (
    user_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    university_id VARCHAR(50) UNIQUE NOT NULL,
    email VARCHAR(255) UNIQUE NOT NULL,
    password_hash TEXT NOT NULL,

    role SMALLINT NOT NULL
        CHECK (role IN (1, 2, 3)), 

    account_status SMALLINT NOT NULL
        CHECK (account_status IN (1, 2, 3)),

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- =============================================
-- 2. COURSE
-- =============================================

CREATE TABLE course (
    course_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    course_code VARCHAR(50) UNIQUE NOT NULL,
    course_name VARCHAR(255) NOT NULL,
    description TEXT,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- =============================================
-- 3. COURSE OFFERING
-- =============================================

CREATE TABLE course_offering (
    offering_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    course_id BIGINT NOT NULL,
    professor_id BIGINT NOT NULL,
    academic_year VARCHAR(20) NOT NULL,
    semester VARCHAR(50) NOT NULL,
    room VARCHAR(100),

    offering_status SMALLINT NOT NULL
        CHECK (offering_status IN (1, 2, 3, 4)),

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_offering_course
        FOREIGN KEY (course_id) REFERENCES course(course_id),

    CONSTRAINT fk_offering_professor
        FOREIGN KEY (professor_id) REFERENCES users(user_id)
);


-- =============================================
-- 4. LECTURE SCHEDULE
-- =============================================

CREATE TABLE lecture_schedule (
    schedule_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    offering_id BIGINT NOT NULL,

    day_of_week SMALLINT NOT NULL
        CHECK (day_of_week IN (1, 2, 3, 4, 5, 6, 7)),

    start_time TIME NOT NULL,
    end_time TIME NOT NULL,
    room VARCHAR(100),
    effective_from DATE,
    effective_until DATE,

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_schedule_offering
        FOREIGN KEY (offering_id)
        REFERENCES course_offering(offering_id),

    CONSTRAINT chk_schedule_time
        CHECK (end_time > start_time)
);


-- =============================================
-- 5. LECTURE SESSION
-- =============================================

CREATE TABLE lecture_session (
    session_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    schedule_id BIGINT,
    offering_id BIGINT NOT NULL,
    session_date DATE NOT NULL,
    start_datetime TIMESTAMP NOT NULL,
    end_datetime TIMESTAMP NOT NULL,

    status SMALLINT NOT NULL
        CHECK (status IN (1, 2, 3, 4)),

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_session_schedule
        FOREIGN KEY (schedule_id)
        REFERENCES lecture_schedule(schedule_id),

    CONSTRAINT fk_session_offering
        FOREIGN KEY (offering_id)
        REFERENCES course_offering(offering_id),

    CONSTRAINT chk_session_time
        CHECK (end_datetime > start_datetime)
);


-- =============================================
-- 6. ENROLLMENT
-- =============================================

CREATE TABLE enrollment (
    enrollment_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    student_id BIGINT NOT NULL,
    offering_id BIGINT NOT NULL,
    reviewed_by BIGINT,

    enrollment_status SMALLINT NOT NULL
        CHECK (enrollment_status IN (1, 2, 3, 4)),

    requested_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    reviewed_at TIMESTAMP,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_enrollment_student
        FOREIGN KEY (student_id) REFERENCES users(user_id),

    CONSTRAINT fk_enrollment_offering
        FOREIGN KEY (offering_id)
        REFERENCES course_offering(offering_id),

    CONSTRAINT fk_enrollment_reviewer
        FOREIGN KEY (reviewed_by) REFERENCES users(user_id)
);


-- =============================================
-- 7. FACE REPRESENTATION
-- =============================================

CREATE TABLE face_representation (
    face_representation_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL UNIQUE,
    face_embeddings JSONB NOT NULL,

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_face_user
        FOREIGN KEY (user_id) REFERENCES users(user_id)
);


-- =============================================
-- 8. TASK
-- =============================================

CREATE TABLE task (
    task_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    student_id BIGINT NOT NULL,
    parent_task_id BIGINT,

    title VARCHAR(255) NOT NULL,
    description TEXT,

    source_type SMALLINT NOT NULL
        CHECK (source_type IN (1, 2)),

    priority SMALLINT NOT NULL
        CHECK (priority IN (1, 2, 3, 4)),

    status SMALLINT NOT NULL
        CHECK (status IN (1, 2, 3, 4)),

    start_date TIMESTAMP,
    due_date TIMESTAMP,
    estimated_duration INTEGER,

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    completed_at TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_task_student
        FOREIGN KEY (student_id) REFERENCES users(user_id),

    CONSTRAINT fk_task_parent
        FOREIGN KEY (parent_task_id) REFERENCES task(task_id)
);


-- =============================================
-- 9. REMINDER
-- =============================================

CREATE TABLE reminder (
    reminder_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    student_id BIGINT NOT NULL,
    task_id BIGINT,
    session_id BIGINT,

    reminder_datetime TIMESTAMP NOT NULL,

    reminder_status SMALLINT NOT NULL
        CHECK (reminder_status IN (1, 2, 3)),

    title VARCHAR(255),
    description TEXT,

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_reminder_student
        FOREIGN KEY (student_id) REFERENCES users(user_id),

    CONSTRAINT fk_reminder_task
        FOREIGN KEY (task_id) REFERENCES task(task_id),

    CONSTRAINT fk_reminder_session
        FOREIGN KEY (session_id) REFERENCES lecture_session(session_id)
);


-- =============================================
-- 10. NOTIFICATION
-- =============================================

CREATE TABLE notification (
    notification_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL,
    reminder_id BIGINT,

    type SMALLINT NOT NULL
        CHECK (type IN (1, 2, 3)),

    title VARCHAR(255) NOT NULL,
    message TEXT NOT NULL,
    is_read BOOLEAN NOT NULL DEFAULT FALSE,

    sent_at TIMESTAMP,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_notification_user
        FOREIGN KEY (user_id) REFERENCES users(user_id),

    CONSTRAINT fk_notification_reminder
        FOREIGN KEY (reminder_id) REFERENCES reminder(reminder_id)
);


-- =============================================
-- 11. AI CONVERSATION
-- =============================================

CREATE TABLE ai_conversation (
    conversation_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL,
    title VARCHAR(255),

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_conversation_user
        FOREIGN KEY (user_id) REFERENCES users(user_id)
);


-- =============================================
-- 12. AI MESSAGE
-- =============================================

CREATE TABLE ai_message (
    message_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    conversation_id BIGINT NOT NULL,

    sender_type SMALLINT NOT NULL
        CHECK (sender_type IN (1, 2)),

    message_content TEXT NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_message_conversation
        FOREIGN KEY (conversation_id)
        REFERENCES ai_conversation(conversation_id)
);


-- =============================================
-- 13. ATTENDANCE RECORD
-- =============================================

CREATE TABLE attendance_record (
    attendance_record_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    session_id BIGINT NOT NULL,
    student_id BIGINT NOT NULL,
    manually_modified_by_user_id BIGINT,

    attendance_status SMALLINT NOT NULL
        CHECK (attendance_status IN (1, 2, 3, 4)),

    verification_method SMALLINT NOT NULL
        CHECK (verification_method IN (1, 2)),

    check_in_time TIMESTAMP,
    presence_percentage NUMERIC(5, 2),
    modification_reason TEXT,

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_attendance_session
        FOREIGN KEY (session_id)
        REFERENCES lecture_session(session_id),

    CONSTRAINT fk_attendance_student
        FOREIGN KEY (student_id) REFERENCES users(user_id),

    CONSTRAINT fk_attendance_modifier
        FOREIGN KEY (manually_modified_by_user_id)
        REFERENCES users(user_id)
);


-- =============================================
-- 14. ATTENDANCE ACCIDENT
-- =============================================

CREATE TABLE attendance_accident (
    attendance_accident_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    session_id BIGINT NOT NULL,
    student_id BIGINT NOT NULL,
    resolved_by BIGINT,

    incident_type SMALLINT NOT NULL
        CHECK (incident_type IN (1, 2, 3, 4)),

    description TEXT,

    status SMALLINT NOT NULL
        CHECK (status IN (1, 2, 3, 4)),

    reported_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    resolved_at TIMESTAMP,
    resolution_notes TEXT,

    CONSTRAINT fk_accident_session
        FOREIGN KEY (session_id)
        REFERENCES lecture_session(session_id),

    CONSTRAINT fk_accident_student
        FOREIGN KEY (student_id) REFERENCES users(user_id),

    CONSTRAINT fk_accident_resolver
        FOREIGN KEY (resolved_by) REFERENCES users(user_id)
);

COMMIT;
