# Synora Backend (ASP.NET Core Web API)

Central backend for **Synora – AI Smart Attendance & Productivity Assistant**, targeting **.NET 9 (`net9.0`)** and **PostgreSQL 19 (`SYNORA_db`)** via Entity Framework Core + Npgsql.

## Solution Structure

- `Synora.API` – ASP.NET Core Web API host (controllers, middleware, Swagger, JWT auth, configuration)
- `Synora.Application` – DTOs, service interfaces, validators, business contracts
- `Synora.Domain` – Core entities, enums (`short`-backed for `SMALLINT`), domain exceptions
- `Synora.Infrastructure` – EF Core `AppDbContext`, entity configurations, auth/JWT services, AI clients, background services
- `Synora.Tests` – Unit and integration tests (xUnit)
- `database/scripts/` – Versioned, non-destructive SQL scripts applied to `SYNORA_db`

## Local Setup

1. **Configure PostgreSQL connection string & JWT signing key using .NET User Secrets:**

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SYNORA_db;Username=postgres;Password=YOUR_PASSWORD" --project Synora.API/Synora.API.csproj
   dotnet user-secrets set "Jwt:SecretKey" "<STRONG_RANDOM_SECRET_AT_LEAST_32_CHARS>" --project Synora.API/Synora.API.csproj
   ```

2. **(Optional, Development only) Replace placeholder sample password hashes:**

   Replaces only accounts still using `TEMP_HASH_REPLACE_BEFORE_LOGIN` with unique salted PBKDF2 hashes:

   ```powershell
   dotnet run --project Synora.API/Synora.API.csproj -- --seed-dev-passwords "YOUR_DEV_PASSWORD"
   ```

3. **Build and test:**

   ```powershell
   dotnet build
   dotnet test
   ```

4. **Run the API:**

   ```powershell
   dotnet run --project Synora.API/Synora.API.csproj
   ```

5. **Verify endpoints:**
   - Swagger UI (Development): `/swagger` (use **Authorize** with your JWT access token)
   - API health: `GET /api/health`
   - PostgreSQL connectivity health: `GET /api/health/db`
   - Auth: `/api/auth/register`, `/api/auth/login`, `/api/auth/refresh`, `/api/auth/logout`, `/api/auth/logout-all`
   - Users: `/api/users/me`, `/api/users/me/change-password`, and admin endpoints under `/api/users`

## Database Policy

- `SYNORA_db` is treated as the source of truth. Do **not** run destructive migrations or recreate the database.
- Schema changes are reviewed and stored in `database/scripts/`.
- All restricted-value columns use `SMALLINT` mapped to C# `: short` enums.
- All timestamp columns are `timestamp without time zone`; the backend standardizes on UTC values with `DateTimeKind.Unspecified` via `IDateTimeProvider`.
