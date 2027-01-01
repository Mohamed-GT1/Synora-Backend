# Synora Backend (ASP.NET Core Web API)

Central backend for **Synora – AI Smart Attendance & Productivity Assistant**, targeting **.NET 9 (`net9.0`)** and **PostgreSQL 19 (`SYNORA_db`)** via Entity Framework Core + Npgsql.

## Solution Structure

- `Synora.API` – ASP.NET Core Web API host (15 controllers, middleware, Swagger, JWT auth, config-driven CORS)
- `Synora.Application` – DTOs, service interfaces, AI client abstractions
- `Synora.Domain` – Core entities (16 tables), `: short` enums (`SMALLINT`), domain exceptions
- `Synora.Infrastructure` – EF Core `AppDbContext` + Fluent configurations, auth/academic/attendance/productivity/AI services, background reminder worker
- `Synora.Tests` – xUnit unit tests (`UnitTests/`) and in-memory API integration tests (`IntegrationTests/`)
- `database/scripts/` – Versioned, non-destructive SQL scripts (`001`–`005`) applied to `SYNORA_db`

## API Endpoint Groups

| Module | Route Prefix | Auth / Access |
|---|---|---|
| Health | `/api/health` | Public |
| Authentication | `/api/auth` | Anonymous login/register/refresh/logout; Auth logout-all |
| Users | `/api/users` | Auth (`/me`); Administrator (management & approvals) |
| Courses | `/api/courses` | Auth (read); Administrator (write) |
| Course Offerings / Groups | `/api/course-offerings` | Scoped read; Admin write; Admin/assigned Prof attendance policy |
| Enrollments | `/api/enrollments` | Student request/my/withdraw; Administrator approve/reject/list |
| Lecture Schedules | `/api/lecture-schedules` | Scoped read; Administrator write |
| Lecture Sessions | `/api/lecture-sessions` | Scoped read; Admin/assigned Prof write & generate |
| Face Registration | `/api/face-registration` | Scoped status; Student register (`501` until AI contract ready) |
| Attendance | `/api/attendance` | Student my/stats/verify; Admin/assigned Prof manual/correct/stats |
| Attendance Incidents | `/api/attendance-incidents` | Student report/my; Admin/assigned Prof review/resolve/reject |
| Tasks | `/api/tasks` | Student (owner-only CRUD, hierarchy, filtering, cancel, safe delete) |
| Reminders | `/api/reminders` | Student (task, lecture session, and standalone reminders) |
| Notifications | `/api/notifications` | Auth (owner-only inbox, unread count, read/unread, mark-all-read) |
| AI Conversations | `/api/ai/conversations` | Student (owner-only chat history, `501` AI stub, atomic task accept) |

## Local Setup

1. **Configure PostgreSQL connection string & JWT signing key using .NET User Secrets:**

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SYNORA_db;Username=postgres;Password=YOUR_PASSWORD" --project Synora.API/Synora.API.csproj
   dotnet user-secrets set "Jwt:SecretKey" "<STRONG_RANDOM_SECRET_AT_LEAST_32_CHARS>" --project Synora.API/Synora.API.csproj
   ```

2. **(Optional, Development only) Replace placeholder sample password hashes:**

   ```powershell
   dotnet run --project Synora.API/Synora.API.csproj -- --seed-dev-passwords "YOUR_DEV_PASSWORD"
   ```

3. **Key configuration flags (`appsettings.json` / `appsettings.Development.json`):**
   - `Reminders:WorkerEnabled` — `true` in production (`appsettings.json`), `false` in `Development` so existing due sample reminders are not mutated automatically. Enable with `--Reminders:WorkerEnabled=true` when testing delivery.
   - `Cors:AllowedOrigins` — empty array `[]` by default; add frontend origins (e.g. `["http://localhost:3000"]`) once known.
   - `Attendance:DefaultLateThresholdMinutes` — system fallback (`15`) when `course_offering.late_threshold_minutes` is `null`.
   - `Attendance:DefaultLatePresencePercentage` — `null` pending university policy confirmation.

4. **Build and test:**

   ```powershell
   dotnet build
   dotnet test
   ```

5. **Run the API:**

   ```powershell
   dotnet run --project Synora.API/Synora.API.csproj
   ```

   - Swagger UI (Development): `/swagger` (use **Authorize** with your JWT access token)
   - Sample HTTP requests: [Synora.API/Synora.API.http](Synora.API/Synora.API.http)

## Database Policy

- `SYNORA_db` is treated as the source of truth. Do **not** run destructive migrations or recreate the database.
- Schema changes are reviewed and stored as numbered SQL scripts under `database/scripts/` (`001`–`005`).
- All restricted-value columns use `SMALLINT` mapped to C# `: short` enums (`JsonStringEnumConverter` on JSON).
- All timestamp columns are `timestamp without time zone`; the backend standardizes on UTC values with `DateTimeKind.Unspecified` via `IDateTimeProvider`.

## External AI Integrations Pending

Both AI clients use safe default stubs returning `501 Not Implemented` until the AI developer provides the API contracts:
- `IFaceRecognitionClient` → `NotConfiguredFaceRecognitionClient`
- `IProductivityAiClient` → `NotConfiguredProductivityAiClient`
