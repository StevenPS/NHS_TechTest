# MPFT Clinic Space

An internal web app for staff to request clinical space, and for administrators to accept or reject those requests.

Requesters choose a building (Region → Site → Building), give the booking times, cost code and budget holder, and track their requests. Administrators see every request, filter and sort the list, and accept or reject each one. The requester is then emailed the decision.

## Screenshots

All 17 screenshots, in order with captions, are in **[docs/ClinicSpace-Screenshots.pdf](docs/ClinicSpace-Screenshots.pdf)**. The individual images are in [`docs/screenshots/`](docs/screenshots/):

| Step | Screenshots |
|---|---|
| Sign in | [Sign in](docs/screenshots/Login.png), [failed sign-in](docs/screenshots/LoginFail.png) |
| Create a request | [Form](docs/screenshots/RequestClinicalSpace.png), [validation errors](docs/screenshots/RequestClinicalSpaceFail.png), [submitted](docs/screenshots/RequestClinicalSpaceSuccess.png) |
| Requester | [Home](docs/screenshots/RequesterHome.png), [My requests with statuses](docs/screenshots/MyRequests.png), [request details](docs/screenshots/RequestDetails.png) |
| Administrator | [Home](docs/screenshots/AdminHome.png), [all requests](docs/screenshots/AllRequests.png), [filtered and sorted](docs/screenshots/AllRequestsFiltered.png), [request details](docs/screenshots/AdminRequestDetails.png) |
| Accept or reject | [Accept dialog](docs/screenshots/AcceptRequestDialog.png), [reject dialog](docs/screenshots/RejectRequestDialog.png), [decision recorded](docs/screenshots/RequestDecisionConfirmation.png) |
| Email notification | [`.eml` files in `dev-emails`](docs/screenshots/EmailFileOutput.png), [email opened in Outlook](docs/screenshots/Email.png) |

## Tech stack

| Layer | Choice |
|---|---|
| API | ASP.NET Core 11 (controllers), ProblemDetails |
| Data | EF Core 11, SQL Server LocalDB (SQL Server 2025), ASP.NET Core Identity schema |
| Client | React 19 + TypeScript, Vite 8, Tailwind CSS v4, React Router |
| Tests | xUnit v3 on Microsoft Testing Platform; SQLite in-memory for service tests |

## Solution layout

```
src/
  ClinicSpace.Domain           entities (requests, locations), service contracts and their DTOs, IEmailSender
  ClinicSpace.Infrastructure   EF Core AppDbContext and migrations, service implementations, Identity,
                               dev data seeders, audit timestamps, FileEmailSender and email templates
  ClinicSpace.Api              HTTP API (controllers, request/response contracts)
tests/
  ClinicSpace.Infrastructure.Tests  service tests on SQLite in-memory
client/                          Vite + React SPA
docs/                            exercise handout, exercise data, screenshots
scripts/                         build, test and start scripts
```

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download) (pinned in `global.json`)
- Node.js 22.22+ (developed on Node 26 LTS)
- SQL Server LocalDB, which ships with Visual Studio or the SQL Server Express installer

## Quick start (scripts)

PowerShell scripts in [`scripts/`](scripts/) wrap the common tasks. They work in Windows PowerShell 5.1 and in PowerShell 7 (`pwsh`):

| Script | What it does |
|---|---|
| `.\scripts\start.ps1 [-SkipMigrations]` | Applies migrations, starts the API in the background and the client in the foreground; Ctrl+C stops both |
| `.\scripts\build.ps1 [-Configuration Release]` | Restores tools, builds the .NET solution, installs client packages if needed, builds the client |
| `.\scripts\test.ps1 [-SkipClient]` | Runs `dotnet test`, then lints and type-checks the client |

If script execution is blocked on your machine, run a script with `powershell -ExecutionPolicy Bypass -File .\scripts\start.ps1`.

## Run locally (manual steps)

```bash
# 1. Restore the local EF Core CLI tool
dotnet tool restore

# 2. Create the database from migrations (LocalDB: database "ClinicSpace")
dotnet ef database update -p src/ClinicSpace.Infrastructure -s src/ClinicSpace.Api

# 3. Start the API (https://localhost:7196); in Development it seeds users and locations on start
dotnet run --project src/ClinicSpace.Api --launch-profile https

# 4. In a second terminal, start the client (http://localhost:5173)
cd client
npm install
npm run dev
```

Open http://localhost:5173 and sign in with one of the demo accounts below. The Vite dev server proxies `/api` to the API. To check the API and database on their own, open https://localhost:7196/api/health, which answers `{"status":"OK","database":"connected"}`, or `503` if the database cannot be reached.

To use full SQL Server or SQL Server Express instead of LocalDB, change only `ConnectionStrings:DefaultConnection` in `src/ClinicSpace.Api/appsettings.Development.json` (for example `Server=.\SQLEXPRESS;...`).

## Demo data (development only)

When the API starts in the Development environment it seeds demo data from [`docs/Practical Exercise Data - Applications Developer B6.xlsx`](docs/). Seeding only adds what is missing and never changes existing rows, so restarting is safe. Neither seeder runs outside Development.

### Users

The `Admin` and `Requester` roles and the 14 users from the **Users** sheet. Sign in with the **email address**.

| Role | Accounts | Password |
|---|---|---|
| Admin | `pat.jones@example.nhs.uk`, `aman.singh@…`, `sam.taylor@…`, `jordan.brown@…` | `AdminPass!23` |
| Requester | `riley.green@example.nhs.uk`, `alex.evans@…`, `morgan.wood@…`, `sara.khan@…`, `jamie.clarke@…`, `lee.wilson@…`, `casey.hughes@…`, `taylor.patel@…`, `drew.cooper@…`, `kai.morris@…` | `Password123!` |

All accounts use the `@example.nhs.uk` domain. These passwords come with the exercise data and are for local development only.

### Locations

The Region → Site → Building hierarchy from the **Buildings** sheet: 11 regions, 22 sites and 44 buildings. The rows are copied into `LocationDevDataSeeder` rather than read from the spreadsheet at runtime, so the app needs no Excel library and the seed data is reviewed in code. Matching is by name, so a building added to the list is created on the next start, and nothing is deleted or renamed.

## Email notifications

When an administrator accepts or rejects a request, the requester is emailed the decision. Emails are **written to files, not sent**: `FileEmailSender` saves each one as an `.eml` file and logs its path.

| Setting | Default | Meaning |
|---|---|---|
| `Email:Directory` | `dev-emails` | Folder for `.eml` files. A relative path is relative to the API's working directory, which is `src/ClinicSpace.Api` when run with `dotnet run` or the scripts, so emails land in `src/ClinicSpace.Api/dev-emails/`. |
| `Email:From` | `no-reply@clinicspace.example` | The From address on every email. |

Set them in `appsettings.Development.json` or as environment variables (`Email__Directory`). The folder is created when the first email is written and is git-ignored.

**To verify:**

1. Sign in as `riley.green@example.nhs.uk` and create a request.
2. Sign out, sign in as `pat.jones@example.nhs.uk`, open the request from **All requests** and accept or reject it.
3. The API log shows `Email "…" to riley.green@example.nhs.uk written to …\dev-emails\<timestamp>-<id>.eml`.
4. Open that file in a mail client (Outlook, Thunderbird, Windows Mail) or any text editor. It holds the decision, the building and the booking times in UK time.

## Tests

```bash
dotnet test
```

Tests cover the Infrastructure services (authentication, current user, seeders, locations, requests, admin decisions and concurrency, audit timestamps, email templates and the file sender). They need no database server: they use SQLite in-memory. `.\scripts\test.ps1` also lints and type-checks the client.

## Assumptions and trade-offs

The main shortcuts taken for the exercise, and what a live system would do instead. The sections below give more detail on some of them.

| Area | What this app does | Why, and what a live system would do |
|---|---|---|
| Sign-in | ASP.NET Core Identity, email and password, cookie | The handout asks for simple sign-in. A live deployment would use Microsoft Entra ID (single sign-on, MFA, joiners and leavers handled centrally). |
| Room clashes | Not checked. Two requests can be for the same building at the same time | Accepting a request is an administrator's decision, and the data has buildings, not rooms. Clash detection would need rooms and their capacity, and a check when a request is accepted. |
| Requester details | Not copied onto the request. Name and email are read from the user account when shown or emailed | Keeps one source of truth. If a user's name or email changes, old requests show the new details. A live system might snapshot them for audit. |
| Email timing | Sent after the decision is saved, not in the same transaction | If sending fails, the error is logged and the decision stands, so the requester may not be told. A live system would write an outbox row in the transaction and send it from a background worker with retries. |
| Email delivery | Written to `.eml` files; no SMTP sender | The handout accepts a file. A live system would add an `IEmailSender` for NHSmail SMTP or GOV.UK Notify. |
| Tests | Infrastructure service tests only; no API (controller or HTTP) tests and no front-end tests | The business rules live in the services, so that is where the tests went in the time available. Next would be API tests with `WebApplicationFactory` (auth, `403` for requesters on `/api/admin/*`, ProblemDetails) and React Testing Library or Playwright tests for the forms. |
| Cost code | Free text, required, up to 50 characters | No list of valid cost codes was supplied. A live system would validate it against the finance system. |
| Times | Stored in UTC (`datetimeoffset`). The browser converts the user's local times on submit and shows times in the viewer's time zone. Emails use UK time (Europe/London) | One unambiguous stored value. Staff are UK-based, so the email can assume UK time. |
| Paging | None. Lists return every matching request | Out of scope for the exercise. Paging would go in the database query alongside the admin list's sort. |
| Editing and cancelling | A request cannot be edited or withdrawn once submitted, and a decision cannot be undone | Not in the handout. |

## Design decisions

- **.NET 11 (STS)** rather than .NET 10 (LTS): .NET 11 is the latest stable release. The trade-off is a shorter support window (18 months instead of 3 years).
- **LocalDB** for development: it runs the same SQL Server engine with nothing extra to install. Migrations are SQL Server-specific; tests build their schema with `EnsureCreated()` on SQLite.
- **No separate Application layer:** service contracts live in Domain and their implementations in Infrastructure, next to the `AppDbContext` they use. An extra project and an `IAppDbContext` abstraction added indirection without isolating anything.
- **Audit timestamps** (`CreatedAt`, `UpdatedAt`) are set by an EF Core interceptor on save, not by the code that changes an entity, and `CreatedAt` cannot be changed after insert.

### Authentication

- **ASP.NET Core Identity with a cookie**, as the handout asks for simple username and password sign-in. Passwords are stored as Identity's salted PBKDF2 hashes. There is no self-registration: users come only from the seeder.
- **Sign in by email.** The user name is set to the email address. A failed sign-in always returns the same `401` "Invalid email or password." so it does not reveal which accounts exist.
- **Roles** are `Admin` and `Requester` (the names used in the exercise data), stored in `AspNetRoles`. Each user has one role.
- **Identity's default password policy; lockout is off.** Both are deliberate simplifications for the exercise, with Entra owning account protection in a live deployment.
- **Cookie:** `.ClinicSpace.Auth`, HttpOnly, Secure, SameSite=Strict, Identity's default 14-day sliding expiry. The API answers `401`/`403` instead of redirecting, and the SPA decides where to go.
- **CSRF:** the SPA calls `GET /api/auth/antiforgery`, which sets a readable `XSRF-TOKEN` cookie, and echoes it in an `X-XSRF-TOKEN` header. A global filter rejects any POST/PUT/PATCH/DELETE without a valid token (`400`), login included. The token is tied to the user, so the SPA gets a fresh one after signing in or out.
- **Endpoints:** `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me`.
- **SPA:** every page except `/sign-in` needs a signed-in user; `<RequireRole>` guards role-only pages. After sign-in the user returns to the page they asked for, but only if it is a path on this site.

### Filtering and sorting the admin list

- **Endpoint:** `GET /api/admin/requests?status=&sort=` (admins only). `status` is `Submitted`, `Accepted` or `Rejected`; leave it out for every status. `sort` is `-submitted` (the default, newest first), `submitted`, `start` or `-start`; a leading `-` sorts descending. An unknown value is a `400` ValidationProblem.
- **Sorted in the database,** with the request id breaking ties, so requests with the same start always appear in the same order.
- **Filters are kept in the page URL,** so a refresh or shared link shows the same list, and "Back to all requests" on a request returns to the list as it was filtered.
- **SQLite tests store `DateTimeOffset` as a sortable number,** because SQLite cannot `ORDER BY` one. `AppDbContext` only does this for the SQLite provider; SQL Server keeps `datetimeoffset` and the migrations are unchanged.

### Accepting and rejecting requests

- **Endpoints:** `POST /api/admin/requests/{id}/accept` and `/reject` (admins only), with the request's `concurrencyStamp` in the body. Success is `204`. A request that is already decided, or that changed since the admin loaded it, is a `409` ProblemDetails; an unknown id is a `404`.
- **Optimistic concurrency:** each decision replaces the request's `ConcurrencyStamp`, which is an EF Core concurrency token, so if two admins decide the same request the first one wins and the second gets a `409`.
- **Times in emails are UK time** (Europe/London), so a summer booking stored as 09:00 UTC reads 10:00.

## AI-assisted development

This project was built with [Claude Code](https://claude.com/claude-code) as a pair programmer, with every change reviewed before it was committed.

- **Planning:** the handout was broken into vertical slices, each a GitHub issue (Step 0 walking skeleton through Step 9 polish) with its own branch and pull request. The `grill-me` skill (in [`.agents/skills/`](.agents/skills/)) was used to question requirements and design choices before coding.
- **Test first:** most slices start with a commit of failing service tests (`test: … (red)`) followed by the implementation that makes them pass (`feat: … (green)`), then the UI.
- **Keeping scope in check:** AI output was trimmed where it went beyond the handout (issue #11, "Consolidate AI changes", removed out-of-scope code before moving on).
- **Attribution:** commits written with Claude carry a `Co-Authored-By` trailer, so `git log` shows which changes it helped with.
- **What stayed with me:** the design decisions and trade-offs above, reviewing diffs, and running the app to check each slice end to end.
