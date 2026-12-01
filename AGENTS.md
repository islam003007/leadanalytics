# LeadAnalytics

Bitrix24 lead analytics assessment. This repository contains the **backend/API** and the
**React frontend**.

## Status

- Backend: working end-to-end against the real `.ae` Bitrix24 trial portal (REST 3.0 after enabling Classic CRM).
- Sync: full import, incremental polling, manual sync, webhook endpoint, soft deletes.
- Auth: single-admin cookie login; all dashboard reads require authentication.
- Tests: 37 unit + 33 integration tests passing.
- Frontend: React/Vite dashboard implemented; 66 Vitest/RTL tests and 12 Playwright E2E tests pass; lint and production build pass.
- Production: `Dockerfile.production` builds the SPA into the API image; `render.yaml` + `render.env.example` are ready for Render/Neon.
- Demo data: 10 fictional `LA Demo ...` leads exist in the trial portal, assigned to the admin only.
- The outbound webhook still points at a closed quick-tunnel URL; recreate it with the deployed URL.

## Repo map

```text
LeadAnalytics.Api/            Minimal API host, endpoints, auth, OpenAPI
LeadAnalytics.Infrastructure/ EF Core/Npgsql, Bitrix24 client, background sync, auth services
LeadAnalytics.Application/    CQRS handlers, validators, options, DTOs
LeadAnalytics.Domain/         Lead + BitrixSyncState entities, constants, errors
LeadAnalytics.SharedKernel/   Result/Error/ErrorType primitives (no dependencies)
LeadAnalytics.UnitTests/      Fast tests, no Docker
LeadAnalytics.IntegrationTests/ HTTP + PostgreSQL tests (Testcontainers, Docker required)
LeadAnalytics.Web/            React 19 + Vite dashboard (login, charts, leads table)
LeadAnalytics.Api/Dockerfile.production  production image: React build served from API wwwroot
render.yaml                    Render free Docker service blueprint
render.env.example             production env reference; copy to ignored render.env
```

Dependencies point downward: `Api → Infrastructure → Application → Domain → SharedKernel`.

## Commands

```bash
# Local secrets
cp .env.example .env
# Values containing '$' MUST be single-quoted in .env; Docker Compose interpolates unquoted values.

# API + PostgreSQL + Seq
docker compose up --build
# API      http://localhost:18081
# Swagger  http://localhost:18081/swagger
# Health   http://localhost:18081/health
# Seq      http://localhost:5342
# Postgres localhost:5433

docker compose logs -f api
docker compose down          # keep data
docker compose down -v       # reset local DB + Seq

# Build
dotnet restore
dotnet build LeadAnalytics.slnx -m:1

# Tests (this SDK requires --project; a bare project path is rejected)
dotnet test --project LeadAnalytics.UnitTests/LeadAnalytics.UnitTests.csproj --no-build
dotnet test --project LeadAnalytics.IntegrationTests/LeadAnalytics.IntegrationTests.csproj --no-build

# Migrations
dotnet tool restore
dotnet ef migrations add <Name> -p LeadAnalytics.Infrastructure -s LeadAnalytics.Api

# Frontend
cd LeadAnalytics.Web
npm install
npm run dev      # http://localhost:5173, proxies /api to :18081
npm run lint
npm run test
npm run test:coverage
npm run build
npm run test:e2e # requires Docker API + demo data and Playwright browsers
```

Integration tests use Testcontainers PostgreSQL, so Docker Desktop + WSL integration must be running.

## Architecture conventions

- Minimal API; every endpoint implements `IEndpoint` with `Feature` + `EndpointArea`.
- One use case per file under `Application/Features/<Feature>/`, validator in the same file.
- Queries/commands keep their response + validator + handler together; standalone enums/records get their own file.
- Handlers return `Result`/`Result<T>`; endpoints map with `CustomResults.Problem`.
- Expected failures use `Error.NotFound/Conflict/Problem/Forbidden` and return `Result`.
- Configuration holes, corruption, and impossible states throw `AppException`; anything unexpected bubbles to the global 500 handler.
- Handlers/validators are `internal`; tests see them through `InternalsVisibleTo`.
- Scrutor registers handlers and wraps them with logging + validation decorators. No MediatR.
- `IAppDbContext` is the Application-layer persistence boundary; `AppDbContext` implements it.
- All application timestamps are UTC `DateTime` (`Kind = Utc`); parse Bitrix offsets once at the HTTP boundary with `.UtcDateTime`.
- Never hand-edit EF migrations.

## API and auth

- Base route: `/api/v1`.
- Cookie auth: `POST /auth/login`, `POST /auth/logout`, `GET /auth/me`.
- Login/logout cookie work lives in `IAdminAuthService` (Application abstraction, Infrastructure implementation); `LoginCommand` and `LogoutCommand` call it.
- Protected: leads, dashboard, filter options, `GET /sync/status`, `POST /sync`.
- Public: `/health`, `/auth/login`, Bitrix webhook.
- The Bitrix webhook is the only Bitrix-facing route; `GET /sync/status` and `POST /sync?mode=...` are admin-cookie routes.
- Bitrix webhook payload/token validation lives in `ProcessBitrixWebhookCommand`. Invalid, unsupported, oversized, or token-mismatch webhook calls are logged and acknowledged with 200; processing failures return 500 so Bitrix can retry.
- Login is rate-limited per IP (`RateLimit:LoginPermitLimit`, default 5/minute).
- Dashboard period values are exact enum names: `Today`, `Last7Days`, `Last30Days`, `ThisMonth`, `LastMonth`, `Custom`.
- Cookie auth assumes the frontend is same-site (Vite proxy locally, reverse proxy in production). Cross-site hosting needs `SameSite=None; Secure` plus credentialed CORS.

## Bitrix24 notes

- **Classic CRM (with Leads) is required.** Bitrix24 defaults to Simple CRM, where leads do not exist and v3 lead methods return `403`. The portal is now in Classic CRM and v3 is the default (`BITRIX24_API_VERSION=V3`); v2 remains a configurable fallback.
- `BITRIX24_WEBHOOK_URL` is the **base** inbound webhook URL only, ending in `/rest/1/<token>/`; no method or query string.
- Webhook events contain only the lead ID. The handler fetches the full lead via `crm.lead.get`.
- Webhook authenticity uses `auth[application_token]` matched against `BITRIX24_OUTBOUND_TOKEN`. Empty token means polling-only and the webhook reports not configured.
- v2 name resolution: `crm.status.list` for status/source names and `user.get` for assignee names, cached in-process for 10 minutes.
- Sync invariants: unique `BitrixId`, upsert, skip older `UpdatedAtUtc`, soft delete via `IsDeleted`, full sync reconciles missing rows.
- Rate limit is ~2 req/s; the client serializes calls with a 500 ms minimum interval and retries 429/503.
- Background sync runs every `BITRIX24_SYNC_INTERVAL_MINUTES` (default 5).
- Temporary `LA Test ...` records were deleted after verification; do not write test records to Bitrix without explicit approval, and never assign them to another employee.

## Frontend

- React 19 + Vite + TypeScript, Tailwind CSS v4, Recharts, TanStack Query, React Router.
- Pages: `/login`, `/` dashboard, `/leads`; lead details use a drawer.
- The API client always uses `credentials: 'include'`; Vite proxies `/api` to `http://localhost:18081` so the cookie is same-origin.
- `npm run build` runs `tsc -b` then Vite; `npm run lint` is oxlint.
- `npm run test` runs Vitest + React Testing Library; `npm run test:coverage` enforces thresholds.
- `npm run test:e2e` runs Playwright against the local Docker API and demo data. It reads
  `E2E_USERNAME`/`E2E_PASSWORD` or the root `.env`; `.auth/` and Playwright output are ignored.
- Keep the frontend same-origin with the API. Local uses Vite; production uses the one-origin
  `Dockerfile.production` image.
- The production image is separate from local Compose. Do not make local `docker compose` depend on
  `render.env` or the production Dockerfile.
- The frontend is not in Docker Compose; run it as a host dev server locally. Production serves it
  from the API `wwwroot`.

## Database

- PostgreSQL only; `timestamptz`; EF Core migrations run at API startup.
- Store UTC `DateTime` (`Kind = Utc`); dashboard date filters are interpreted in `ANALYTICS_TIMEZONE` (default `Africa/Cairo`).
- Options validation fails startup for an invalid Bitrix URL/timezone (`Bitrix24OptionsValidator`, `AnalyticsOptionsValidator`).
- Local DB volume: `lead-analytics-db-data`.

## Concurrency

- `BitrixSyncLock` (singleton) prevents overlapping full/incremental syncs.
- `LeadWriteLock` (singleton) serializes lead upserts/deletes between webhooks and sync pages.
- Lock order is always **sync lock → lead write lock**; never reverse it.
- Both locks are process-local. Multi-instance deployments need a PostgreSQL advisory lock or a distributed lock.

## Gotchas

- If build fails with `Unable to find fallback package folder 'C:\Program Files (x86)\...'`, Visual Studio rewrote `obj/project.assets.json` with Windows paths. Run `dotnet restore` again (repo `NuGet.config` clears fallback folders).
- `docker compose` may warn that volumes were created by an older compose project. It is harmless; `docker compose down -v` recreates them.
- `.env` admin passwords containing `$` must be single-quoted; otherwise Compose strips `$VAR`.
- Keep internal timestamps as UTC `DateTime`; `DateTimeOffset` is only transient at offset boundaries (Bitrix parsing, local date-start resolution, cookie expiry, rate limiter). Npgsql rejects non-UTC `DateTime` for `timestamptz`.
- Bitrix v3 `updatedTime` filters reject fractional seconds; format as whole-second ISO UTC (`yyyy-MM-ddTHH:mm:ssZ`).
- `crm.lead.add` on this portal defaults new leads to `CONVERTED`; use `crm.lead.update` to vary statuses for demos.
- Vite HMR does not always detect edits on the `/mnt/d` mount. If a change does not appear, restart `npm run dev`.
- The demo dataset is intentional for the live demo; do not create or delete Bitrix records without approval.
- Production files: `render.env` is ignored; `render.env.example` is the template. Render does not read the file automatically.
- The production Dockerfile intentionally has its own multi-stage build; keep the local Dockerfile/Compose independent.
