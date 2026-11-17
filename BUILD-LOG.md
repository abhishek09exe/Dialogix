# Dialogix — Build Log

A running, append-only log of every implementation step: what was done, the exact
commands/files involved, and **why** it was done that way. This exists because chat
history can get trimmed over a long session — this file is the persistent source of
truth for "what happened and why." See [Dialogix-Project-Plan.md](./Dialogix-Project-Plan.md)
for the overall checklist/roadmap this log tracks against.

**How this file is maintained:** after every meaningful step, a new dated entry is
appended below (never edited/deleted retroactively, so it stays a true history).

---

## Environment Notes (useful context, not steps)

- OS: Windows. Working root: `C:\learnings\Dialogix`.
- `.NET SDK`: both 8.0.428 and 10.0.300 installed. We target **.NET 10** (LTS) for this project.
- ⚠️ **.NET 11 is now the latest release** (as of Nov 2026), so `dotnet add package` without
  a version pin grabs the newest package version targeting `net11.0`, which is incompatible
  with our `net10.0` projects (NU1202 error). **Always pin EF Core packages to `--version 10.*`.**
- Docker Desktop installed and running (v29.9.3). MSSQL will run containerized for dev
  (not the user's separately-installed local SQL Server instance), so the dev setup matches
  what ships later in Kubernetes.
- `npm`/`node` had been broken (nvm-windows symlink pointing at an inaccessible stale profile
  folder, `EPERM` errors) — **fixed** by reinstalling Node.js directly (now v26.13.1 / npm 11.20.0),
  bypassing the broken nvm-windows setup.
- This org's content-exclusion policy blocks file creation for `.env` / `.env.example` paths
  (even as placeholder templates) — these must be created manually by the user, never by the
  assistant, and instructions are given in chat/this log instead.

---

## Phase 1 — Repo & Local Dev Scaffolding

**What:** Created folder structure (`frontend/`, `backend/`, `ml/`, `infra/{k8s,helm,terraform}/`,
`.github/workflows/`), root `.gitignore` (covers .NET/Node/ML artifacts/Terraform state/Docker
secrets), `.editorconfig` (per-language formatting rules), and updated root `README.md` with
project description + repo layout.

**Why:** Standard monorepo layout so every concern (app code, ML artifacts, infra-as-code, CI)
has an obvious home before any code is written.

---

## Phase 2 — Backend Core (.NET + MSSQL)

### Step 2.1 — Solution & Project Scaffolding

**Commands:**
```
dotnet new sln -n Dialogix
dotnet new webapi -n Dialogix.Api -o src/Dialogix.Api --use-controllers
dotnet new classlib -n Dialogix.Domain -o src/Dialogix.Domain
dotnet new classlib -n Dialogix.Infrastructure -o src/Dialogix.Infrastructure
dotnet sln add <all three .csproj>
dotnet add Dialogix.Infrastructure reference Dialogix.Domain
dotnet add Dialogix.Api reference Dialogix.Domain
dotnet add Dialogix.Api reference Dialogix.Infrastructure
```
Removed template placeholder files (`Class1.cs` x2, `WeatherForecast.cs`, `WeatherForecastController.cs`).

**Why a 3-project split (Domain / Infrastructure / Api):**
- `Dialogix.Domain` — pure business entities, zero dependency on EF Core/ASP.NET. The "what
  the business is about" layer.
- `Dialogix.Infrastructure` — EF Core `DbContext`, migrations, DB-facing config. Depends on
  Domain; nothing except Api depends on it.
- `Dialogix.Api` — controllers, `Program.cs`, DI wiring. Depends on both.

  Benefit: swapping databases later only touches `Infrastructure`; business rules in `Domain`
  stay untouched and DB concerns can't leak into them.

Used `--use-controllers` (attribute-routed MVC controllers) instead of the newer Minimal API
template style, since it's the more conventional/learnable pattern matching typical real-world
.NET codebases.

Noted (not yet acted on): template flagged `Microsoft.OpenApi` 2.0.0 with a known high-severity
vulnerability (NU1903) — to revisit before anything resembling "production."

### Step 2.2 — Domain Entities

**Files:** `src/Dialogix.Domain/Entities/{User,Conversation,ConversationMember,Message}.cs`

**Schema/relationships:**
- `User` ↔ `Conversation` is many-to-many, modeled via an **explicit join entity**
  `ConversationMember` (composite key `ConversationId`+`UserId`) rather than a plain EF
  many-to-many, because we need extra fields on the membership itself (`Role`, `JoinedAt`),
  and later an `IsAiAssistant` flag use-case on `User` for the bot pseudo-user.
- `Message` belongs to one `Conversation` and one `User` (sender).
- `Message.IsFlaggedToxic` (nullable bool) is a placeholder field for the Phase 5 ML.NET
  toxicity classifier — null until scored.

### Step 2.3 — EF Core Packages (version pinning issue + fix)

**What happened:** `dotnet add package Microsoft.EntityFrameworkCore.SqlServer` (no version)
installed v11.0.0, which only targets `net11.0` → build error NU1202 (incompatible with our
`net10.0` projects), because .NET 11 is now the latest release and NuGet resolves to the
newest version by default.

**Fix:** re-ran with explicit `--version 10.*` for `Microsoft.EntityFrameworkCore.SqlServer`
and `Microsoft.EntityFrameworkCore.Design` (added to both `Infrastructure` and `Api` — `Api`
needs it too since it's the "startup project" `dotnet-ef` runs migrations against). Resolved
to `10.0.15` successfully.

**Lesson:** always pin EF Core major version to match the target framework's major .NET
version when a newer .NET release exists.

### Step 2.4 — DbContext + Fluent Configurations

**Files:**
- `src/Dialogix.Infrastructure/Persistence/DialogixDbContext.cs`
- `src/Dialogix.Infrastructure/Persistence/Configurations/{User,Conversation,ConversationMember,Message}Configuration.cs`

**Why Fluent API config classes (`IEntityTypeConfiguration<T>`) instead of data-annotation
attributes on entities:** keeps `Domain` entities free of EF-specific attributes — all DB
mapping concerns stay in `Infrastructure`. `DbContext.OnModelCreating` uses
`ApplyConfigurationsFromAssembly(...)` to auto-discover every config class instead of listing
them manually.

**Cascade-delete gotcha (important EF Core + SQL Server lesson):** Both `ConversationMember`
and `Message` reference `User`. If both of those FKs *and* their `Conversation` FKs were set
to `Cascade`, SQL Server can reject the schema with "may cause cycles or multiple cascade
paths." Fix applied: the `Conversation → {ConversationMember, Message}` FKs cascade (deleting
a conversation cleans up its memberships/messages), but the `User → {ConversationMember,
Message}` FKs use `DeleteBehavior.Restrict` instead — this avoids the SQL Server conflict *and*
better reflects intent (don't silently wipe chat history by deleting a user account).

### Step 2.5 — Docker Compose for MSSQL + Connection String via User Secrets

**Files:** `docker-compose.yml` (repo root) — defines an `mssql` service
(`mcr.microsoft.com/mssql/server:2022-latest`), healthcheck via `sqlcmd`, persisted volume
`mssql-data`, password sourced from `${MSSQL_SA_PASSWORD}` (from a local `.env` file, not committed).

**Why containerize MSSQL instead of using the user's local SQL Server install:** keeps dev
environment reproducible across machines and consistent with what gets containerized for
Kubernetes later (Phase 7+), rather than depending on host-specific installs.

**`Program.cs` change:** registered `DialogixDbContext` via `AddDbContext<T>`, reading the
connection string from configuration key `ConnectionStrings:DefaultConnection`.

**Why User Secrets instead of `appsettings.Development.json`:** User Secrets writes to a JSON
file under the Windows profile (`%APPDATA%\Microsoft\UserSecrets\<guid>\secrets.json`),
physically outside the repo folder — impossible to accidentally commit, unlike
`appsettings.*.json` which lives in-repo. `dotnet user-secrets init` only adds a `UserSecretsId`
GUID (safe to commit) to the `.csproj` as a pointer to that external file.

**Manual action required from the user (can't be done by the assistant — org content-exclusion
policy blocks `.env`-pattern file creation, and secrets shouldn't flow through chat anyway):**
1. Create `C:\learnings\Dialogix\.env` with `MSSQL_SA_PASSWORD=<your password>`
2. From `backend/src/Dialogix.Api`, run:
   `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=Dialogix;User Id=sa;Password=<same password>;TrustServerCertificate=True;"`

**Status:** ⏳ Waiting on the user to complete the two manual steps above before starting the
MSSQL container and running the first EF Core migration.

---

## Next Up (not yet started)
- Start the MSSQL container (`docker compose up -d`), verify healthcheck passes
- First EF Core migration (`dotnet ef migrations add InitialCreate`) + `dotnet ef database update`
- Confirm schema created correctly against the running container
