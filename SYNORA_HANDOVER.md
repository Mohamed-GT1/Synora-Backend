# Synora Backend — Project Handover Document

> **Generated:** 2027-01-01 (via direct inspection of repository files and live PostgreSQL `SYNORA_db`)
> **Repository Root:** `C:\Users\DELL\source\repos\Synora`
> **Specification Source:** `c:\Users\DELL\Documents\synora\synora instructions.md` (and original backup `c:\Users\DELL\Documents\synora\synora_DB_backup_26-12`)
> **Note:** Per user instruction, other diagrams/files in `c:\Users\DELL\Documents\synora\` (such as `* SD.png`, `erdplus*.png`, `synora_ddl.sql`) were **NOT** used.

---

## 1. Project Overview

### Purpose & Architecture
**Synora – AI Smart Attendance & Productivity Assistant** is a unified university platform combining:
1. **AI Smart Attendance System** — facial-recognition attendance verification (via an external AI component), manual attendance management, attendance statistics, and incident reporting/resolution.
2. **AI Productivity Assistant** — manual/AI-assisted task management, hierarchical subtasks, reminders (task, lecture, and standalone), notifications, and persisted AI chat history.

The ASP.NET Core Web API serves as the **central integration layer** between PostgreSQL, separate frontend apps, and separately developed AI services. Frontends and AI services must **never** connect directly to PostgreSQL.

### Technologies, Frameworks, Libraries & Database
| Component | Actual Inspected Value |
|---|---|
| .NET SDK Installed | `9.0.321` only (`.NET 10` is **not** installed) |
| Target Framework | `net9.0` across all 5 projects |
| Database | PostgreSQL `19.0` on `x86_64-windows` (`SYNORA_db`, `localhost:5432`, user `postgres`) |
| ORM | `Npgsql.EntityFrameworkCore.PostgreSQL` `9.*` (`9.0.4` resolved earlier) |
| Auth / Password Hashing | `Microsoft.AspNetCore.Authentication.JwtBearer` `9.*`, `System.IdentityModel.Tokens.Jwt` `8.*`, `Microsoft.Extensions.Identity.Core` `9.*` (`PasswordHasher<User>`, PBKDF2) |
| DI / Options | `Microsoft.Extensions.DependencyInjection.Abstractions` `9.*`, `Microsoft.Extensions.Configuration.Abstractions` `9.*`, `Microsoft.Extensions.Options.ConfigurationExtensions` `9.*` |
| API Docs | `Swashbuckle.AspNetCore` `7.*` (Swagger UI at `/swagger` in `Development`) |
| Hosting / Background | `Microsoft.Extensions.Hosting.Abstractions` `9.*` (`ReminderWorkerService`) |
| Testing | `xUnit` `2.9.2`, `Microsoft.NET.Test.Sdk` `17.12.0`, `xunit.runner.visualstudio` `2.8.2`, `coverlet.collector` `6.0.2`, `Microsoft.AspNetCore.Mvc.Testing` `9.*` |
| Version Control | **Git initialized** on branch `main`, remote `origin` = `https://github.com/Mohamed-GT1/Synora-Backend.git` (last committed snapshot: `d5d3404 phases 1-5`; Phases 6–8 changes currently uncommitted) |
| Secrets | .NET User Secrets (`UserSecretsId = 836a9804-9cd6-412f-86a7-b984ac9ff0d0` on `Synora.API`). Keys present: `ConnectionStrings:DefaultConnection`, `Jwt:SecretKey` (values omitted) |

### Solution & Project Structure
```text
C:\Users\DELL\source\repos\Synora\
├── .gitignore
├── README.md
├── Synora.sln
├── SYNORA_HANDOVER.md
├── database/scripts/
│   ├── 001_phase3_account_status_and_refresh_token.sql
│   ├── 002_rename_section_to_group.sql
│   ├── 003_add_late_threshold_to_course_offering.sql
│   ├── 004_phase6_productivity_indexes.sql
│   ├── 005_phase7_ai_indexes.sql
│   └── synora_ddl.sql       (untracked file present in working tree; not created by agent)
├── Synora.Domain/
│   ├── Entities/          (16 entity classes matching the 16 DB tables)
│   ├── Enums/             (SynoraEnums.cs — 16 short-backed enums)
│   └── Exceptions/        (AppException.cs)
├── Synora.Application/
│   ├── DependencyInjection.cs  (empty placeholder)
│   ├── DTOs/              (Academic, Ai, Attendance, Auth, Common, Productivity, Users)
│   ├── Interfaces/        (IAcademicServices, IAiConversationService, IAttendanceServices, IAuthServices, IDateTimeProvider, IFaceRecognitionClient, IProductivityAiClient, IProductivityServices)
│   ├── Services/          (empty placeholder)
│   └── Validators/        (empty placeholder)
├── Synora.Infrastructure/
│   ├── Academic/          (5 services + AcademicHelpers)
│   ├── AI/                (NotConfiguredFaceRecognitionClient, NotConfiguredProductivityAiClient, AiConversationService)
│   ├── Attendance/        (3 services + AttendanceHelpers + AttendanceOptions)
│   ├── Authentication/    (AuthService, UserService, JwtTokenService, JwtOptions, PasswordHasherService, DevPasswordSeeder, UserMapper)
│   ├── BackgroundServices/(ReminderWorkerOptions, ReminderProcessor, ReminderWorkerService)
│   ├── Persistence/       (AppDbContext + 16 IEntityTypeConfiguration classes)
│   ├── Productivity/      (TaskService, ReminderService, NotificationService, ProductivityHelpers)
│   ├── Time/              (DateTimeProvider)
│   └── DependencyInjection.cs
├── Synora.API/
│   ├── Controllers/       (15 controllers)
│   ├── Extensions/        (empty placeholder)
│   ├── Filters/           (empty placeholder)
│   ├── Middleware/        (GlobalExceptionMiddleware)
│   ├── Services/          (CurrentUserService)
│   ├── Properties/launchSettings.json
│   ├── Program.cs
│   ├── appsettings.json
│   └── appsettings.Development.json
└── Synora.Tests/
    ├── IntegrationTests/  (ApiIntegrationTests.cs — 38 passing in-memory tests)
    └── UnitTests/         (7 unit test classes; 27 passing tests)
```

---

## 2. Requirements and Approved Decisions

### Key Requirements from `synora instructions.md`
- Treat actual PostgreSQL schema as the source of truth; do **not** recreate the database or delete existing sample data.
- Never silently modify the database schema; explain and request approval before applying changes.
- All restricted-value columns must remain `SMALLINT` mapped to C# `: short` enums (no strings, no PostgreSQL native enums).
- Preserve support for **standalone reminders** (`task_id = NULL` AND `session_id = NULL`).
- Preserve separation between **reminders** and **notifications**.
- Preserve separation between **attendance incidents** (`attendance_accident`) and **attendance records** (`attendance_record`); reporting an incident must not automatically alter attendance.
- Do **not** implement facial recognition algorithms or NLP in .NET.
- Do **not** invent AI service API contracts or confidence thresholds.
- Never expose EF Core entities directly, password hashes, or raw facial embeddings through ordinary endpoints.
- Use transactions for multi-record changes.
- Keep architecture lean (avoid unnecessary packages/boilerplate).

### Approved Architectural & Database Decisions
1. **Target framework:** `net9.0` (since only .NET SDK `9.0.321` is installed; user approved instead of `.NET 10`).
2. **Solution layout:** `.sln` directly at `C:\Users\DELL\source\repos\Synora\` (no extra `Synora.Backend/` wrapper folder).
3. **Database-first / no EF Migrations:** Existing `SYNORA_db` is managed via versioned SQL scripts under `database/scripts/`. Zero EF Core migration files and no migrations history table in PostgreSQL.
4. **Timestamp convention:** All DB timestamp columns are `timestamp without time zone`. Backend standardizes on **UTC values with `DateTimeKind.Unspecified`** via `IDateTimeProvider.UnspecifiedUtcNow`.
5. **Lean service architecture:** No MediatR and no generic repository-over-EF wrappers. Services inject `AppDbContext` directly, returning DTOs and throwing typed `AppException` subclasses mapped to RFC 7807 `ProblemDetails`.
6. **JSON enum serialization:** `JsonStringEnumConverter` is enabled in `Program.cs` so API JSON uses readable enum names (e.g., `"Student"`, `"PendingApproval"`) while PostgreSQL stores `SMALLINT`.
7. **Self-registration with Admin approval:** Both `Student` and `Professor` can self-register (`POST /api/auth/register`), starting in `AccountStatus.PendingApproval (4)`. `Administrator` self-registration is blocked. Extended `users_account_status_check` to `1..5` (`4 = PendingApproval`, `5 = Rejected`).
8. **DB-backed refresh tokens:** Added `public.refresh_token` storing only SHA-256 hashes of CSPRNG opaque tokens, with rotation and reuse detection.
9. **Dev password seeder:** CLI flag `--seed-dev-passwords "<password>"` on `Synora.API`, allowed **only** in `Development`, updating only rows with `TEMP_HASH_REPLACE_BEFORE_LOGIN`.
10. **Naming & grouping (`group_name`):** Renamed `course_offering.section` → `group_name` (avoids SQL reserved keyword `GROUP`) and constraint `uq_offering_course_term_section` → `uq_offering_course_term_group`. C#/JSON property name is `Group` / `group`.
11. **One professor per group (NO co-teaching):** Confirmed by user ("I don't want multiple professors teaching the same section, but I want same professor can teach more than one section"). No `course_offering_professor` join table exists.
12. **Enrollment approvals:** **Admin only** can approve/reject enrollment requests (professors cannot approve/reject or list all enrollments).
13. **Per-offering lateness threshold:** Added nullable `course_offering.late_threshold_minutes` (`CHECK 0..180` or `NULL`), configurable by Admin or assigned Professor via `PATCH /api/course-offerings/{id}/attendance-policy`, falling back to `Attendance:DefaultLateThresholdMinutes` (`15` in `appsettings.json`).
14. **Face check-in session state:** Allowed **only** when `lecture_session.status == InProgress (2)`. `Scheduled`, `Completed`, and `Cancelled` return `409 Conflict`.
15. **AI face-recognition abstraction:** Clean `IFaceRecognitionClient` interface with `NotConfiguredFaceRecognitionClient` returning `501`. Zero speculative HTTP contracts or thresholds.
16. **Task deletion policy (Phase 6):** Support both `Cancelled` status and safe hard delete; deleting a task with subtasks or linked reminders returns `409 Conflict` (matching DB `NO ACTION` FKs). Manual task creation always forces `SourceType = Manual (1)`.
17. **Reminder association & worker safety (Phase 6):** Reminders support task, lecture session (`Approved` enrollment required), or standalone (`task_id = NULL` AND `session_id = NULL`); supplying both `taskId` and `sessionId` returns `400 Bad Request`. Only `Scheduled` reminders can be updated/cancelled. Background worker uses PostgreSQL `FOR UPDATE SKIP LOCKED` and is gated by `Reminders:WorkerEnabled` (`true` in `appsettings.json`, `false` in `appsettings.Development.json`).
18. **Notification delivery channel (Phase 6):** In-app PostgreSQL `notification` rows only for now (no SignalR/email/push). Automatic `Attendance` notifications from Phase 5 events are deferred to a follow-up.
19. **Productivity indexes (Phase 6):** Applied `004_phase6_productivity_indexes.sql` (`idx_reminder_due_scheduled`, `idx_notification_user_read_created`, `idx_task_student_status_due`).
20. **AI Productivity abstraction & send-message safety (Phase 7):** `IProductivityAiClient` with `NotConfiguredProductivityAiClient` returning `501 Not Implemented` (no invented AI contract). `POST /api/ai/conversations/{id}/messages` calls the AI client **before** persisting, saving both user & assistant messages atomically so `501`/errors leave zero orphaned messages.
21. **AI conversation access & deletion (Phase 7):** `/api/ai/conversations` is `Student`-only and owner-scoped. `DELETE` atomically removes child `ai_message` rows and the parent `ai_conversation`.
22. **AI task acceptance batch (Phase 7):** `POST /api/ai/conversations/{id}/accept-tasks` validates `1..50` items (dates, duration, priority, existing parent ownership, or in-batch `parentIndex < i`) and inserts all tasks atomically with `SourceType = AI (2)` and `Status = Pending (1)`.
23. **AI indexes (Phase 7):** Applied `005_phase7_ai_indexes.sql` (`idx_ai_conversation_user_updated`, `idx_ai_message_conversation_created`).
24. **Config-driven CORS (Phase 8):** `Cors:AllowedOrigins` defaults to `[]` in `appsettings.json`; policy is registered and enabled only when non-empty origins are configured (no wildcard `AllowAnyOrigin`).

### User Roles & Permissions Summary
- **Student (`1`):** View/edit own profile & password; browse courses and active/upcoming offerings; submit/view/withdraw own enrollments; view schedules/sessions of enrolled groups; check own face status & register face (currently `501`); face check-in (currently `400` placeholder / `501` AI); view own attendance & statistics; report/view own attendance incidents; manage own tasks & hierarchies, reminders (task, session, standalone), and notifications.
- **Professor (`2`):** View/edit own profile & password; browse courses; view **only assigned** offerings, enrolled rosters, schedules, and sessions; create/update/generate/change status of sessions for assigned groups; set `late_threshold_minutes` for assigned groups; view face status of students enrolled in assigned groups; create manual attendance, correct attendance, view session/offering attendance & statistics for assigned groups; view, mark `UnderReview`, `Resolve` (with optional explicit correction), and `Reject` incidents for assigned groups; manage own notifications. **Cannot** approve/reject enrollments, manage users/courses/schedules, or access student `/api/tasks` & `/api/reminders`.
- **Administrator (`3`):** Full user management (list, pending, create, update, status, approve/reject registrations); manage courses, course offerings/groups, lecture schedules (CRUD); approve/reject/list all enrollments; access all academic, session, face status, attendance, statistics, and incident endpoints; manage own notifications.

### Unfinalized / Deferred Decisions
- Exact policy for **`Late` presence percentage** (currently `Attendance:DefaultLatePresencePercentage` is `null` in `appsettings.json`; manual corrections supply explicit `0–100`).
- Confirm whether **`Excused` should count as attended** in `AttendanceHelpers.ComputeStatistics` (currently `(Present + Late + Excused) / Total * 100`).
- External **AI face-recognition contract** (URL, auth, request/response JSON, confidence threshold handled by AI service).
- External **AI productivity assistant contract** (chat endpoint, conversation context, structured task generation format).
- **Automatic `Attendance` notifications** from Phase 5 events (manual attendance creation/correction, incident resolution/rejection) — deferred follow-up.
- **Future notification push channels** (SignalR / email / push) beyond in-app DB polling.
- **Refresh token strategy for production** (cookie vs. body storage, token TTL tuning, cleanup job for expired tokens).
- **CORS policy** (none configured yet; will be needed once separate frontend origin is known).
- **HTTPS / deployment configuration** (dev certificate trust, hosting, env-var secrets).
- Whether to drop/rotate dev sample passwords and rotate `Jwt:SecretKey` before any shared use.

---

## 3. Implementation Progress — Phases 1–8

### Verification Status Legend
- **Implemented & Verified:** Code present in repo, compiled cleanly, unit tests pass, and live DB/E2E checks verified.
- **Implemented (Partially Tested):** Code present and compiled; specific paths cannot run E2E yet (e.g., unconfigured external AI).
- **Planned (Not Implemented):** Not built yet.

### Phase 1 — Project Setup *(Implemented & Verified)*
- **Implemented:** 5-project `net9.0` solution (`Synora.sln`), DI extensions, `AppDbContext`, `IDateTimeProvider`/`DateTimeProvider`, `AppException` hierarchy, `GlobalExceptionMiddleware`, `HealthController`, Swagger UI, `.gitignore`, `README.md`, `UserSecretsId`.
- **Key Files:** `Synora.sln`, `Synora.API/Program.cs`, `Synora.API/Middleware/GlobalExceptionMiddleware.cs`, `Synora.API/Controllers/HealthController.cs`, `Synora.Domain/Exceptions/AppException.cs`, `Synora.Infrastructure/Time/DateTimeProvider.cs`.
- **DB Changes:** None.
- **Endpoints:** `GET /api/health`, `GET /api/health/db`.
- **Tests:** `DateTimeProviderTests` (2/2 pass). Live HTTP checks returned `200 OK` on both health endpoints.
- **Caveat:** `GET /api/health/db` calls `dbContext.Database.CanConnectAsync()` — tests EF Core's PostgreSQL connection and credentials, **not** a query against a mapped entity table.

### Phase 2 — Database Integration *(Implemented & Verified)*
- **Implemented:** All 16 `: short` enums (`SynoraEnums.cs`), 16 entity classes (originally 15 + `RefreshToken` added in Phase 3), 16 `IEntityTypeConfiguration<T>` classes, `AppDbContext` exposing all 16 `DbSet<T>` properties.
- **Naming adaptations:** `task` → `TaskItem` (avoids `System.Threading.Tasks.Task` collision); `attendance_accident` → `AttendanceIncident`; `course_offering.group_name` → `Group`.
- **DB Changes:** None in Phase 2 (schema matched original backup). Subsequent approved SQL scripts were synced back into entities/configurations.
- **Tests:** `AppDbContextModelTests` (7/7 pass). Fresh live read-only introspection (`DbVerify`) against `SYNORA_db` confirmed: **16/16 tables, all columns, types, nullability, identity, defaults, PK/UQ/FK/CHECK constraint names, `0` discrepancies**, and full `AsNoTracking()` + `.Include()` queries succeeded on every `DbSet`.

### Phase 3 — Authentication & Authorization *(Implemented & Verified)*
- **Implemented:** Self-registration (`PendingApproval`), login (`Active` only), PBKDF2 password hashing, JWT Bearer auth + Swagger **Authorize**, DB-backed refresh tokens (SHA-256 hash, rotation, reuse detection), logout & logout-all, profile view/update, password change (revokes active tokens), full Admin user management & pending approval workflow, dev-only `--seed-dev-passwords`.
- **Key Files:** `AuthController.cs`, `UsersController.cs`, `CurrentUserService.cs`, `AuthService.cs`, `UserService.cs`, `JwtTokenService.cs`, `JwtOptions.cs`, `PasswordHasherService.cs`, `DevPasswordSeeder.cs`, `UserMapper.cs`, `AuthDtos.cs`, `UserDtos.cs`, `PagedResultDto.cs`, `IAuthServices.cs`.
- **DB Changes Applied:**
  - `database/scripts/001_phase3_account_status_and_refresh_token.sql`
  - `database/scripts/002_rename_section_to_group.sql`
- **Endpoints:**
  - `/api/auth`: `POST register` (Anon), `POST login` (Anon), `POST refresh` (Anon), `POST logout` (Anon), `POST logout-all` (Auth)
  - `/api/users`: `GET me`, `PUT me`, `POST me/change-password` (Auth); `GET /`, `GET pending`, `GET {id}`, `POST /`, `PUT {id}`, `PATCH {id}/status`, `POST {id}/approve`, `POST {id}/reject` (Admin)
- **Tests:** `AuthSecurityTests` (5/5 pass). Live E2E test suite during Phase 3: **55/55 passed** (including rotation, reuse cascade revocation, RBAC, password change, suspension revocation). Temporary `e2e.*` rows cleaned up. *(Note: `https://localhost:7093` was not listening during testing; tests ran on `http://localhost:5084`.)*

### Phase 4 — Academic Management *(Implemented & Verified)*
- **Implemented:** Courses CRUD (list/search/get/create/update), Course Offerings/Groups CRUD & roster, Enrollments (Student request/my/withdraw, **Admin-only** list/approve/reject), Lecture Schedules CRUD (overlap prevention, delete blocked when linked sessions exist), Lecture Sessions CRUD + status + idempotent transactional recurring generation (`POST /api/lecture-sessions/generate`).
- **Key Files:** `CoursesController.cs`, `CourseOfferingsController.cs`, `EnrollmentsController.cs`, `LectureSchedulesController.cs`, `LectureSessionsController.cs`, `CourseService.cs`, `CourseOfferingService.cs`, `EnrollmentService.cs`, `LectureScheduleService.cs`, `LectureSessionService.cs`, `AcademicHelpers.cs`, `AcademicDtos.cs`, `IAcademicServices.cs`.
- **DB Changes:** None during Phase 4 (uses `group_name` renamed in script `002`).
- **Endpoints:**
  - `/api/courses`: `GET`, `GET {id}` (Auth); `POST`, `PUT {id}` (Admin)
  - `/api/course-offerings`: `GET`, `GET {id}` (Auth, scoped); `GET {id}/students` (Admin/assigned Prof); `POST`, `PUT {id}` (Admin); `PATCH {id}/attendance-policy` (Admin/assigned Prof — added in Phase 5)
  - `/api/enrollments`: `POST`, `GET my`, `POST {id}/withdraw` (Student); `GET`, `POST {id}/approve`, `POST {id}/reject` (Admin); `GET {id}` (scoped)
  - `/api/lecture-schedules`: `GET`, `GET {id}` (Auth, scoped); `POST`, `PUT {id}`, `DELETE {id}` (Admin)
  - `/api/lecture-sessions`: `GET`, `GET {id}` (Auth, scoped); `POST`, `PUT {id}`, `PATCH {id}/status`, `POST generate` (Admin/assigned Prof)
- **Tests:** `AcademicRulesTests` (2/2 pass). Live E2E test suite against `http://localhost:5084`: **90/90 passed**. Temporary `E2E401` rows cleaned up.

### Phase 5 — Attendance System *(Implemented & Verified for non-AI paths; AI paths Partially Tested)*
- **Implemented:** Per-offering `late_threshold_minutes` policy, `IFaceRecognitionClient` + `NotConfiguredFaceRecognitionClient` (`501`), face registration status (hides raw embeddings, flags sample placeholders), face check-in validation (`InProgress` only, enrollment, duplicate, non-placeholder face), manual attendance create & correction (modifier ID + required reason), student/session/offering queries & statistics, attendance incidents (separate entity, optional atomic explicit correction on resolve).
- **Key Files:** `FaceRegistrationController.cs`, `AttendanceController.cs`, `AttendanceIncidentsController.cs`, `FaceRegistrationService.cs`, `AttendanceService.cs`, `AttendanceIncidentService.cs`, `AttendanceHelpers.cs`, `AttendanceOptions.cs`, `NotConfiguredFaceRecognitionClient.cs`, `AttendanceDtos.cs`, `IAttendanceServices.cs`, `IFaceRecognitionClient.cs`.
- **DB Changes Applied:** `database/scripts/003_add_late_threshold_to_course_offering.sql`.
- **Endpoints:**
  - `PATCH /api/course-offerings/{id}/attendance-policy` (Admin/assigned Prof)
  - `/api/face-registration`: `GET status` (Auth), `GET users/{userId}/status` (Admin/Prof-scoped), `POST` (Student → `501` until AI configured)
  - `/api/attendance`: `POST verify` (Student → `409`/`403`/`400`/`501`), `POST manual`, `PUT {id}/correct`, `GET session/{sessionId}`, `GET offering/{offeringId}`, `GET statistics/offering/{offeringId}` (Admin/assigned Prof); `GET my`, `GET statistics/my` (Student)
  - `/api/attendance-incidents`: `POST`, `GET my` (Student); `GET`, `PATCH {id}/under-review`, `POST {id}/resolve`, `POST {id}/reject` (Admin/assigned Prof); `GET {id}` (scoped)
- **Tests:** `AttendanceRulesTests` (4/4 pass). Live E2E test suite against `http://localhost:5084`: **77/77 passed**. Temporary `E2E501` rows cleaned up.
- **Not Fully Tested (Blocked by External AI Contract / Placeholder Embeddings):**
  - End-to-end happy path for `POST /api/face-registration` (saving real AI-generated embeddings).
  - End-to-end happy path for `POST /api/attendance/verify` (actual AI match + recording `Present`/`Late` in DB; note threshold logic itself *is* unit-tested in `AttendanceRulesTests`).

### Phase 6 — Productivity System *(Implemented & Verified; Worker Commit-Mode Not Yet Run)*
- **Implemented:** Manual task CRUD & hierarchies (self-parent & cycle detection, `CompletedAt` management, `upcoming`/`overdue`/filtering/sorting, `Cancel`, safe hard delete returning `409` on subtasks/reminders), reminders (task, lecture session with `Approved` enrollment check, and **standalone**; rejects both IDs; `Update`/`Cancel` only on `Scheduled`), in-app notifications (paginated inbox, `type`/`isRead` filters, unread count, mark read/unread, mark-all-read), and multi-instance-safe background worker (`ReminderProcessor` / `ReminderWorkerService` using PostgreSQL `FOR UPDATE SKIP LOCKED`, gated by `Reminders:WorkerEnabled`).
- **Key Files:** `TasksController.cs`, `RemindersController.cs`, `NotificationsController.cs`, `TaskService.cs`, `ReminderService.cs`, `NotificationService.cs`, `ProductivityHelpers.cs`, `ReminderWorkerOptions.cs`, `ReminderProcessor.cs`, `ReminderWorkerService.cs`, `ProductivityDtos.cs`, `IProductivityServices.cs`, `appsettings.json`, `appsettings.Development.json`.
- **DB Changes Applied:** `database/scripts/004_phase6_productivity_indexes.sql`.
- **Endpoints:**
  - `/api/tasks` (`Student`): `POST`, `GET`, `GET {id}`, `PUT {id}`, `PATCH {id}/status`, `PATCH {id}/priority`, `POST {id}/cancel`, `DELETE {id}`
  - `/api/reminders` (`Student`): `POST`, `GET`, `GET {id}`, `PUT {id}`, `POST {id}/cancel`
  - `/api/notifications` (`Authorize` — all roles): `GET`, `GET unread-count`, `PATCH {id}/read`, `PATCH {id}/unread`, `POST mark-all-read`
- **Tests:** `ProductivityRulesTests` (4/4 pass; total `24/24` unit tests pass). Live API E2E against `http://localhost:5084` (`Development`, `Reminders:WorkerEnabled = false`): **70/70 passed**. Synthetic rows deleted and `notification_id = 27` (`user_id = 2`) restored to `is_read = false`; final DB counts unchanged (`task=10`, `reminder=10`, `notification=23`, `unread=23`).
- **Not Executed End-to-End:** `ReminderProcessor.ProcessDueRemindersAsync` was checked with `EXPLAIN` inside `BEGIN ... ROLLBACK`, **not** run in commit mode against `SYNORA_db`, because all 10 existing sample reminders are already due (`2026-12-27` to `2027-01-01`).

### Phase 7 — AI Productivity Integration *(Implemented & Verified; AI Reply Stubbed `501`)*
- **Implemented:** `IProductivityAiClient` + `NotConfiguredProductivityAiClient` (`501`), `AiConversationService` (owner-only CRUD/rename/list, atomic `DELETE` removing child messages, chronological message retrieval, atomic send-message calling AI before persisting so `501` leaves zero orphaned rows, validated transactional batch `accept-tasks` inserting `SourceType = AI` tasks with optional `ExistingParentTaskId` or in-batch `ParentIndex`).
- **Key Files:** `AiConversationsController.cs`, `AiConversationService.cs`, `NotConfiguredProductivityAiClient.cs`, `AiDtos.cs`, `IProductivityAiClient.cs`, `IAiConversationService.cs`, `AiConversationConfiguration.cs`, `AiMessageConfiguration.cs`.
- **DB Changes Applied:** `database/scripts/005_phase7_ai_indexes.sql`.
- **Endpoints:**
  - `/api/ai/conversations` (`Student`): `POST`, `GET`, `GET {id}`, `PATCH {id}`, `DELETE {id}`, `GET {id}/messages`, `POST {id}/messages` (`501` until AI configured), `POST {id}/accept-tasks`.
- **Tests:** `AiProductivityRulesTests` (3/3 pass; total `27/27` unit tests pass). Live API E2E against `http://localhost:5084`: **41/41 passed**. All synthetic rows deleted; final counts unchanged (`ai_conversation=3`, `ai_message=12`, `task=10`, `reminder=10`, `notification=23`).
- **Not Executed End-to-End:** Full `POST /api/ai/conversations/{id}/messages` happy path with a live AI reply (blocked until AI developer supplies the contract).

### Phase 8 — Testing & Integration *(Completed & Verified for Contract-Free Backend Scope)*
- **Implemented:** Checked-in `WebApplicationFactory<Program>` integration test suite (`ApiIntegrationTests.cs`, **38 tests** covering `/api/health`, Swagger route inventory across all 15 prefixes, config-driven CORS preflight, `401` anonymous matrix, `403` RBAC matrix, and `400` validation rejections), config-driven CORS (`Cors:AllowedOrigins: []`), updated `Synora.API.http`, updated `README.md`, and created PostgreSQL backup `C:\Users\DELL\Documents\synora\synora_DB_backup_1-1` (`58,197` bytes, 16 tables).
- **Tests:** `dotnet test` — **65/65 passed** (`27` unit + `38` integration), `0` warnings, `0` errors.
- **Remaining External Integrations:** Replace `NotConfiguredFaceRecognitionClient` & `NotConfiguredProductivityAiClient` once the AI developer provides both contracts; configure `Cors:AllowedOrigins` once frontend origins are known; run `ReminderProcessor` in commit mode when ready to process the 10 due sample reminders.

---

## 4. Current Database State (Freshly Inspected from Live `SYNORA_db`)

- **PostgreSQL:** `19.0` on `x86_64-windows`
- **Migrations History Table:** None (`False`)
- **Total Tables:** `16` in `public` schema
- **Delete Rules:** All foreign keys use default `NO ACTION` (no `CASCADE`).

| Table | Rows | Primary Key (`IDENTITY ALWAYS`) | Unique Constraints / Notable Columns / Extra Indexes |
|---|---:|---|---|
| `users` | 9 | `user_id` (`bigint`) | UQ: `email`, `university_id`; `role` `1..3`, `account_status` `1..5`; **0** placeholder password hashes remain |
| `lookup_restricted_values` | 59 | `lookup_id` (`integer`) | UQ: `(category, value)`; documentation table only (no FKs) |
| `refresh_token` | 15 | `refresh_token_id` (`bigint`) | UQ: `token_hash`; IX: `idx_refresh_token_user_id`; FK → `users`; **3 active / 12 revoked** |
| `course` | 4 | `course_id` (`bigint`) | UQ: `course_code` |
| `course_offering` | 4 | `offering_id` (`bigint`) | UQ: `(course_id, academic_year, semester, group_name)`; `late_threshold_minutes` (`integer NULL`, CHECK `0..180`); all 4 sample rows have `group_name='1'`, `room=NULL`, `late_threshold_minutes=NULL` |
| `lecture_schedule` | 4 | `schedule_id` (`bigint`) | CHECK: `day_of_week 1..7`, `end_time > start_time`, `effective_until >= effective_from`; FK → `course_offering` |
| `lecture_session` | 4 | `session_id` (`bigint`) | UQ: `(offering_id, start_datetime)`; CHECK: `status 1..4`, `end_datetime > start_datetime`; nullable `schedule_id` |
| `enrollment` | 20 | `enrollment_id` (`bigint`) | UQ: `(student_id, offering_id)`; CHECK: `enrollment_status 1..4`, `reviewed_at >= requested_at`; nullable `reviewed_by` |
| `face_representation` | 5 | `face_representation_id` (`bigint`) | UQ: `user_id`; `face_embeddings` (`jsonb NOT NULL`); all 5 sample rows are placeholders (`{"sample": true, "embedding": []}`) |
| `task` | 10 | `task_id` (`bigint`) | Self-FK `parent_task_id` (nullable); IX: `idx_task_student_status_due`; CHECK: `source_type 1..2`, `priority 1..4`, `status 1..4`, `due_date >= start_date`, `estimated_duration > 0` |
| `reminder` | 10 | `reminder_id` (`bigint`) | Nullable `task_id` & `session_id` (standalone supported); partial IX: `idx_reminder_due_scheduled` (`WHERE reminder_status = 1`); CHECK: `reminder_status 1..3`; all 10 sample rows are `Scheduled` & already due (`2026-12-27`–`2027-01-01`) |
| `notification` | 23 | `notification_id` (`bigint`) | Nullable `reminder_id`; `is_read DEFAULT false`; IX: `idx_notification_user_read_created`; CHECK: `type 1..3`; all 23 sample rows are unread (`10` Reminder, `5` Attendance, `8` General) |
| `ai_conversation` | 3 | `conversation_id` (`bigint`) | IX: `idx_ai_conversation_user_updated`; FK → `users` |
| `ai_message` | 12 | `message_id` (`bigint`) | IX: `idx_ai_message_conversation_created`; FK → `ai_conversation`; CHECK: `sender_type 1..2` |
| `attendance_record` | 20 | `attendance_record_id` (`bigint`) | UQ: `(session_id, student_id)`; `presence_percentage numeric(5,2)` CHECK `0..100`; nullable `manually_modified_by_user_id` |
| `attendance_accident` | 4 | `attendance_accident_id` (`bigint`) | Separate from `attendance_record`; CHECK: `incident_type 1..4`, `status 1..4`, `resolved_at >= reported_at` |

### Exact `SynoraEnums.cs` Numeric Mappings (`: short` → `SMALLINT`)
- `UserRole`: `Student=1`, `Professor=2`, `Administrator=3`
- `AccountStatus`: `Active=1`, `Suspended=2`, `Deactivated=3`, `PendingApproval=4` *(added)*, `Rejected=5` *(added)*
- `OfferingStatus`: `Upcoming=1`, `Active=2`, `Completed=3`, `Cancelled=4`
- `EnrollmentStatus`: `Pending=1`, `Approved=2`, `Rejected=3`, `Withdrawn=4`
- `LectureSessionStatus`: `Scheduled=1`, `InProgress=2`, `Completed=3`, `Cancelled=4`
- `DayOfWeekValue`: `Sunday=1` .. `Saturday=7` *(maps to `System.DayOfWeek` via `(int)day + 1`)*
- `AttendanceStatus`: `Present=1`, `Late=2`, `Absent=3`, `Excused=4`
- `VerificationMethod`: `FaceRecognition=1`, `Manual=2`
- `AttendanceIncidentType`: `FaceRecognitionFailure=1`, `IncorrectAttendance=2`, `MissingAttendance=3`, `Other=4`
- `AttendanceIncidentStatus`: `Open=1`, `UnderReview=2`, `Resolved=3`, `Rejected=4`
- `TaskSourceType`: `Manual=1`, `AI=2`
- `TaskPriority`: `Low=1`, `Medium=2`, `High=3`, `Urgent=4`
- `TaskStatus` *(alias as `DomainTaskStatus` to avoid clash with `System.Threading.Tasks.TaskStatus`)*: `Pending=1`, `InProgress=2`, `Completed=3`, `Cancelled=4`
- `ReminderStatus`: `Scheduled=1`, `Sent=2`, `Cancelled=3`
- `NotificationType`: `Reminder=1`, `Attendance=2`, `General=3`
- `MessageSenderType`: `User=1`, `Assistant=2`

### Schema Changes Applied vs. Original Spec
1. `001_phase3_account_status_and_refresh_token.sql` — extended `users_account_status_check` (`1..5`), added lookup rows `4` & `5`, created `public.refresh_token`.
2. `002_rename_section_to_group.sql` — renamed `course_offering.section` → `group_name` and `uq_offering_course_term_section` → `uq_offering_course_term_group`.
3. `003_add_late_threshold_to_course_offering.sql` — added nullable `course_offering.late_threshold_minutes` + `chk_offering_late_threshold`.
4. `004_phase6_productivity_indexes.sql` — added `idx_reminder_due_scheduled`, `idx_notification_user_read_created`, and `idx_task_student_status_due`.
5. `005_phase7_ai_indexes.sql` — added `idx_ai_conversation_user_updated` and `idx_ai_message_conversation_created`.

### Current Sample Data Differences / Concerns
- `users` has **9 rows** (the 8 original sample users + `user_id = 9` in `PendingApproval = 4`, created during manual testing). All 9 have non-placeholder password hashes.
- `refresh_token` has **15 rows** (3 active, 12 revoked) from prior logins/testing; no periodic cleanup job exists yet.
- `reminder` has **10 scheduled rows**, all already due (`2026-12-27 00:00:00` to `2027-01-01 00:00:00` UTC, `0` standalone). `Reminders:WorkerEnabled` is `false` in `appsettings.Development.json` so they remain untouched in local development.
- `course_offering` sample rows still have `room = NULL` and `late_threshold_minutes = NULL`. All 4 `lecture_schedule` sample rows have `room` populated.

---

## 5. Current Backend Architecture

- **`Synora.Domain`:** Pure domain layer — 16 entities, 16 `: short` enums, `AppException` hierarchy (`NotFoundException` 404, `ConflictException` 409, `BadRequestException` 400, `UnauthorizedAppException` 401, `ForbiddenException` 403, `FeatureNotConfiguredException` 501). Zero NuGet dependencies.
- **`Synora.Application`:** DTOs with DataAnnotations validation, `PagedResultDto<T>`, service interfaces, `IDateTimeProvider`, `IFaceRecognitionClient`. Minimal DI dependency only.
- **`Synora.Infrastructure`:** `AppDbContext` + 16 Fluent API configurations (`OnModelCreating` auto-loads assembly configurations); service implementations grouped by module (`Authentication/`, `Academic/`, `Attendance/`, `Productivity/`, `BackgroundServices/`, `AI/`, `Time/`); `AddInfrastructure()` binds `JwtOptions`, `AttendanceOptions`, `ReminderWorkerOptions`, registers `AppDbContext` (Npgsql), singletons (`IDateTimeProvider`, `IPasswordHasherService`, `ITokenService`), scoped services, and hosted service `ReminderWorkerService`.
- **`Synora.API`:** 15 REST controllers, `CurrentUserService` (extracts `UserId` & `UserRole` from JWT claims via `IHttpContextAccessor`), `GlobalExceptionMiddleware` (converts `AppException` & unexpected errors to RFC 7807 `ProblemDetails` with `traceId`; hides raw exception message outside `Development`), JWT Bearer validation (`ClockSkew = 30s`), Swagger Bearer auth, `JsonStringEnumConverter`, `--seed-dev-passwords` CLI handler.
- **`Synora.Tests`:** 7 unit test classes (`27/27`) + 1 in-memory integration test class (`38/38`) = **65/65 passing** via `dotnet test`.

**Error Handling & Auth Patterns:**
- `GlobalExceptionMiddleware` handles `AppException` subclasses and unhandled exceptions as `application/problem+json`.
- Request bodies use ASP.NET Core `[ApiController]` + DataAnnotations model validation.
- User identity is always taken from `ICurrentUserService` (JWT claims), never trusted from request body IDs.
- Sensitive fields (`PasswordHash`, `TokenHash`, `FaceEmbeddings`) are never included in DTOs.

---

## 6. Outstanding Work

### Incomplete Features
- **Phase 8:** Automated integration tests in `Synora.Tests/IntegrationTests`, full cross-module E2E testing (including commit-mode `ReminderProcessor` run), CORS configuration, deployment hardening, optional `attendance_record` index if needed.
- **Optional follow-up:** Automatic `Attendance` notifications from Phase 5 events (manual attendance create/correct, incident resolve/reject).
- **Concrete AI clients:** Replace `NotConfiguredFaceRecognitionClient` and `NotConfiguredProductivityAiClient` once the AI developer delivers both contracts.

### Known Issues & Technical Debt
- **Security hygiene:** During an earlier chat turn, `Jwt:SecretKey` was accidentally echoed in tool output from `dotnet user-secrets list`. It is not written in any repo file, but rotate `Jwt:SecretKey` before any shared/deployed environment.
- **DB Backup:** Latest backup saved at `C:\Users\DELL\Documents\synora\synora_DB_backup_1-1` (`58,197` bytes, 16 tables).
- **Uncommitted Phases 6–8 changes & untracked DDL file:** Git **is** initialized (`main`, `origin` on GitHub; last commit `d5d3404 phases 1-5`). Phases 6–8 changes and `database/scripts/synora_ddl.sql` (untracked) are currently uncommitted.
- **No integration test project in repo:** Live E2E tests for Phases 3–6 were run via temporary scratch PowerShell scripts outside the repository and are not checked into `Synora.Tests/IntegrationTests`.
- **Minor cleanup candidates:** 15 leftover `refresh_token` rows (3 active, 12 revoked) and `user_id = 9` (`PendingApproval`) exist in `SYNORA_db`. No expired/revoked refresh-token cleanup job exists yet.
- **Unused/minor template file:** `Synora.API/Synora.API.http` still targets `/weatherforecast/`.
- **Empty placeholder directories:** `Synora.API/Extensions`, `Synora.API/Filters`, `Synora.Application/Services`, `Synora.Application/Validators`, `Synora.Tests/IntegrationTests`.
- **HTTPS launch profile:** `https://localhost:7093` was not active when testing (tests ran on `http://localhost:5084`).
- **`CourseOffering.Room` vs `LectureSchedule.Room`:** Existing sample data stores rooms on `lecture_schedule`, leaving `course_offering.room = NULL`.
- **No `CORS` policy** configured yet for separate frontends.
- **`Excused` formula confirmation:** `AttendanceHelpers.ComputeStatistics` counts `Excused` as attended (`(Present + Late + Excused) / Total * 100`); confirm with university rules.

### External Dependencies
- **AI Developer:** Face registration & verification API contract (URL, auth, request/response, errors, timeouts) and AI productivity assistant API contract (conversation context, structured task output format). Also real facial embeddings to replace the 5 placeholder rows.
- **Frontend Developer(s):** Frontend origins (for CORS), auth token storage preference, and UX expectations for AI-suggested task acceptance.

---

## 7. Next Development Phase — Phase 8 (Testing & Integration)

### Expected Scope
- Checked-in integration tests under `Synora.Tests/IntegrationTests`.
- Config-driven CORS (`Cors:AllowedOrigins`) ready for frontend origins without guessing URLs.
- Replace stale `Synora.API.http` template with real Synora endpoint examples.
- Update `README.md` with full endpoint overview and verification guide.
- Keep `SYNORA_HANDOVER.md` synced and preserve a fresh DB backup (`synora_DB_backup_1-1`).

---

## 8. Instructions for the Next Agent

1. **Read `c:\Users\DELL\Documents\synora\synora instructions.md` before making changes.** Do **not** follow unrelated diagrams/files in that folder unless the user explicitly asks.
2. **Inspect the actual repository and live `SYNORA_db` before implementing anything.** Never rely solely on this handover or prior summaries.
3. **Never silently change approved decisions** (`.NET 9`, `SMALLINT` enums, `group_name`, single professor per group, Admin-only enrollment approvals, `InProgress`-only face check-in, per-offering `late_threshold_minutes`, UTC `Unspecified` timestamps, standalone reminders, separate reminders/notifications & incidents/attendance).
4. **Never invent missing requirements or AI integration contracts.** Keep `IFaceRecognitionClient` (and future AI productivity client) cleanly abstracted until the AI team supplies contracts.
5. **Request explicit approval before any database schema change**, save approved SQL under `database/scripts/`, and never run destructive migrations or delete existing sample data.
6. **Work in small, reviewable phases:** outline tables, endpoints, services, unresolved requirements, and proposed DB changes before each phase; summarize and verify afterward.
7. **Verify every change through actual builds and tests** (`dotnet build`, `dotnet test`, and live API/DB checks when applicable). Clean up synthetic test rows from `SYNORA_db` afterward.
8. **Never claim something was tested when it wasn't.** Clearly separate unit-tested, live E2E-tested, and untested/blocked paths.
9. **Never print or commit secrets** (`ConnectionStrings:DefaultConnection`, `Jwt:SecretKey`). Use `dotnet user-secrets` key names only when checking configuration.

---

## 9. Final Handover Summary

- **Completed & Verified Phases:** Phases 1–8 completed within contract-free backend scope (`65/65` tests passing: `27` unit + `38` integration; `0` build warnings/errors). AI face-recognition and productivity chat endpoints cleanly return `501 Not Implemented` until external AI contracts are delivered.
- **Latest Database Backup:** `C:\Users\DELL\Documents\synora\synora_DB_backup_1-1` (`58,197` bytes, 16 tables, plain SQL `pg_dump`).
- **Remaining Action Items:** Commit Phases 6–8 changes to Git; obtain external AI contracts & real face embeddings from AI developer; populate `Cors:AllowedOrigins` once frontend origins are known; rotate `Jwt:SecretKey` before deployment; confirm `Late` presence percentage & `Excused` attendance formula; optionally wire automatic `Attendance` notifications and commit-mode `ReminderProcessor` live test.
