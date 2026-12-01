# Bitrix24 Lead Analytics

A standalone lead analytics service for a Bitrix24 CRM. It imports leads from Bitrix24 into
PostgreSQL and exposes a small authenticated API for lead search, filtering, details, and a
time-filtered analytics dashboard.

The goal is not to replace Bitrix24 — it is a local read model that makes lead volume, sources,
statuses, and sales-representative performance easy to monitor.

## Stack

| Layer | Technology |
| --- | --- |
| API | .NET 10, ASP.NET Core Minimal API |
| Architecture | Clean Architecture, custom CQRS, Scrutor decorators, FluentValidation |
| Data | PostgreSQL 17, EF Core 10, Npgsql |
| Bitrix24 | REST 3.0 with Classic CRM Leads |
| Frontend | React 19, Vite, TypeScript, Tailwind CSS v4, Recharts, TanStack Query, React Router |
| Auth | Cookie authentication, single admin account, login rate limiting |
| Logging | Serilog (console + Seq) |
| Tests | xunit.v3 on Microsoft.Testing.Platform; Testcontainers PostgreSQL |
| Local infra | Docker Compose: API, PostgreSQL, Seq |

## Architecture

```text
LeadAnalytics.Api            Minimal API endpoints, cookie auth, OpenAPI, problem details
LeadAnalytics.Infrastructure EF Core/Npgsql, Bitrix24 HTTP client, background sync, auth services
LeadAnalytics.Application    CQRS handlers, validators, options, DTOs, sync orchestration
LeadAnalytics.Domain         Lead, BitrixSyncState, constants, domain errors
LeadAnalytics.SharedKernel   Result/Error/ErrorType primitives
LeadAnalytics.Web            React dashboard, login, charts, leads table, details drawer
LeadAnalytics.Api/Dockerfile.production  React build + API served from one origin
render.yaml                     Render free Docker service blueprint
render.env.example              production environment reference
```

Dependencies point downward only. Routes are grouped under `/api/v1`. Every endpoint implements
`IEndpoint`; every use case is a single file under `Application/Features/...`.

## Local setup

Requirements:

- .NET SDK 10
- Docker Desktop with WSL integration enabled
- A Bitrix24 portal with REST API access (the current trial uses the `.ae` regional portal)

```bash
cp .env.example .env
# Fill DB_PASSWORD, ADMIN_PASSWORD, BITRIX24_WEBHOOK_URL, etc.
# Any value containing '$' must be single-quoted in .env.

docker compose up --build
```

| Service | URL |
| --- | --- |
| API | http://localhost:18081 |
| Swagger | http://localhost:18081/swagger |
| Health | http://localhost:18081/health |
| Seq | http://localhost:5342 |
| PostgreSQL | localhost:5433 |
| Frontend dev server | http://localhost:5173 |

The API applies EF Core migrations on startup and starts the Bitrix24 background sync immediately.
The admin credentials are whatever you put in `ADMIN_USERNAME` / `ADMIN_PASSWORD`.

Frontend:

```bash
cd LeadAnalytics.Web
npm install
npm run dev
```

Vite proxies `/api` to `http://localhost:18081`, so the auth cookie stays same-origin.

To reset local data:

```bash
docker compose down -v
docker compose up --build
```

Local development does **not** use the production files (`Dockerfile.production`, `render.yaml`,
`render.env`). Vite remains the local frontend.

## Deploy to Render (free)

Production is intentionally separate from the local setup. The production image builds the React
app and serves it from the API, so login, cookies, and API calls stay on one origin.

Files:

```text
LeadAnalytics.Api/Dockerfile.production   Node build + .NET API + wwwroot
render.env.example                        production environment reference
render.env                                local production secrets (ignored)
render.yaml                                optional Blueprint reference, not used by manual setup
```

`render.env.example` is committed; `render.env` is ignored by Git and Docker. Render does **not**
read `render.env` automatically; copy the values into the Render service environment variables.

### 1. Neon PostgreSQL

Create a dedicated free Neon project/database for this application. Do not reuse another project's
database or owner. Copy the connection string in key/value form:

```text
Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require
```

### 2. Render Web Service

Create a manual Render **Web Service**; the Blueprint path is optional and not required for this
deployment.

Use:

| Field | Value |
| --- | --- |
| Name | `leadanalytics` |
| Region | Frankfurt |
| Branch | `main` |
| Root Directory | leave empty |
| Runtime | Docker |
| Dockerfile Path | `LeadAnalytics.Api/Dockerfile.production` |
| Docker Context Directory | repository root |
| Health Check Path | `/health` |
| Instance Type | Free |
| Auto-Deploy | Yes |

Set these production environment variables in Render:

- `ASPNETCORE_ENVIRONMENT=Production`
- `ASPNETCORE_HTTP_PORTS=10000`
- `ConnectionStrings__Postgres` — the dedicated Neon database
- `Admin__Username` / `Admin__Password`
- `Bitrix24__WebhookUrl` — inbound REST base URL
- `Bitrix24__OutboundToken`
- `Bitrix24__PortalUrl`
- `Bitrix24__Enabled=true`
- `Bitrix24__SyncIntervalMinutes=5`
- `Analytics__TimeZone=Africa/Cairo`
- `Frontend__ServeStaticFiles=true`

Do not set `Frontend__AllowedOrigins__0`; the frontend and API are same-origin.

Do not create a Render Postgres database for this service.

### 3. Verify and connect Bitrix

After deploy, open the Render-generated service URL and verify:

```text
/health
/
/leads
```

The rest of the application is reachable from the same origin.

Create or replace the Bitrix outbound webhook using the Render service URL followed by:

```text
/api/v1/integrations/bitrix24/webhook
```

Copy the new outbound application token into Render and redeploy if needed.

Render free services sleep after inactivity. For a smoother demo, add a free cron ping to `/health`
every 10–14 minutes, or open the app before the review.

### Production build check

```bash
docker build -f LeadAnalytics.Api/Dockerfile.production -t leadanalytics-prod .
docker run --rm -p 18082:10000 --env-file render.env leadanalytics-prod
```

The local Compose stack and Vite workflow remain unchanged.

## Configuration

| Environment variable | Purpose |
| --- | --- |
| `ConnectionStrings__Postgres` | PostgreSQL connection string (Compose supplies it) |
| `ADMIN_USERNAME` / `ADMIN_PASSWORD` | Dashboard login |
| `ANALYTICS_TIMEZONE` | Business timezone for date filters (default `Africa/Cairo`) |
| `BITRIX24_ENABLED` | Enables Bitrix24 integration |
| `BITRIX24_WEBHOOK_URL` | **Base** inbound webhook URL, ending `/rest/1/<token>/` |
| `BITRIX24_OUTBOUND_TOKEN` | Outbound webhook token; empty = polling only |
| `BITRIX24_SYNC_INTERVAL_MINUTES` | Incremental poll interval (default 5) |
| `BITRIX24_PORTAL_URL` | Portal origin for “Open in Bitrix24” links |
| `FRONTEND_ALLOWED_ORIGINS` | CORS origin(s) |

## Bitrix24 integration

### Inbound webhook

The application uses an inbound webhook with the `crm` and `user` scopes to read leads, statuses,
sources, and employee names. The URL must be the base URL:

```text
https://<portal>/rest/1/<token>/
```

Do not include `crm.lead.list`, `.json`, or query parameters.

### Outbound webhook (optional)

If configured, Bitrix24 sends `ONCRMLEADADD`, `ONCRMLEADUPDATE`, and `ONCRMLEADDELETE` events to:

```text
POST /api/v1/integrations/bitrix24/webhook
```

The payload is form-encoded and contains only the lead ID. The handler verifies
`auth[application_token]`, fetches the full lead through the REST API, and upserts it.

If no outbound webhook is configured, the background polling job still keeps data current. The
webhook is an enhancement, not a requirement for correctness.

Malformed, oversized, unsupported, or token-mismatch webhook requests are logged and acknowledged
with `200` so Bitrix does not retry them indefinitely. Processing failures return `500`; polling is
the recovery path.

### Synchronization rules

- Initial startup with an empty database runs a full import.
- After that, a background job polls `crm.lead.list` with a `>DATE_MODIFY` watermark every 5 minutes.
- Manual recovery: admin `POST /api/v1/sync?mode=Incremental|Full` with the admin cookie.
- `BitrixId` is unique; retries/duplicate webhooks cannot create duplicates.
- Out-of-order records never overwrite newer data (compared by Bitrix `DATE_MODIFY`).
- Full sync soft-deletes local leads that no longer exist in Bitrix.
- API errors are logged and surfaced through the sync status endpoint; the API keeps serving stored data.

### REST API version

The portal must be in **Classic CRM** mode with Leads enabled. Simple CRM (the Bitrix24 default) has
no Leads section, and REST 3.0 lead methods return `403` until Classic CRM is enabled. This portal is
Classic CRM, and the integration uses REST 3.0 only.

## API endpoints

| Method | Route | Auth | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/v1/auth/login` | public | Set the admin cookie |
| `POST` | `/api/v1/auth/logout` | cookie | Clear the session |
| `GET` | `/api/v1/auth/me` | cookie | Current admin |
| `GET` | `/api/v1/leads` | cookie | Search/filter/sort/paginate leads |
| `GET` | `/api/v1/leads/{id}` | cookie | Lead details |
| `GET` | `/api/v1/leads/filter-options` | cookie | Status/source/assignee dropdown values |
| `GET` | `/api/v1/dashboard` | cookie | Totals, breakdowns, and trend |
| `POST` | `/api/v1/integrations/bitrix24/webhook` | application token | Bitrix24 outbound events |
| `POST` | `/api/v1/sync` | cookie | Admin sync; optional `mode=Incremental\|Full` |
| `GET` | `/api/v1/sync/status` | cookie | Last sync state and stored lead count |
| `GET` | `/health` | public | PostgreSQL health |

### Leads query

```text
GET /api/v1/leads?page=1&pageSize=25&search=acme
    &statusId=NEW&sourceId=WEB&assignedToId=8
    &sortBy=createdAt&sortDir=desc

GET /api/v1/leads?unassigned=true
```

Supported sort fields: `createdAt`, `name`, `status`, `source`, `assignedTo`. Page size is capped at 100.
`unassigned=true` selects leads without an assignee and cannot be combined with `assignedToId`.

### Dashboard query

```text
GET /api/v1/dashboard?period=Last30Days
GET /api/v1/dashboard?period=Custom&from=2026-11-01&to=2026-11-30
```

Metrics:

- **Total Leads** — all non-deleted leads stored locally.
- **New Leads** — leads created inside the selected period.
- **By Status / Source / Assignee** — leads created inside the selected period.
- **Trend** — leads created inside the period, bucketed hourly for Today, daily for short ranges,
  and weekly/monthly for long ranges.
- **Previous period** — the immediately preceding equivalent range, used for the change percentage.

Timestamps are stored in UTC. Calendar boundaries (Today, This month, etc.) are interpreted in
`ANALYTICS_TIMEZONE`.

## Security

- The dashboard is private: cookie auth is required for every read endpoint.
- Cookie auth assumes a same-site frontend (Vite proxy locally, reverse proxy in production). If the frontend and API are on different sites, set the cookie policy to `SameSite=None; Secure` and enable credentialed CORS.
- The single admin account comes from environment variables; there is no user database.
- Login is rate-limited per IP (default 5 attempts/minute; configurable).
- The inbound webhook URL is a secret and is never sent to the browser.
- Outbound webhooks are verified against the configured application token.
- Admin sync uses the admin cookie; only the Bitrix webhook uses the application token.
- Never commit `.env` or `render.env`. They are ignored by Git and Docker; use `.env.example` and
  `render.env.example` as templates. Rotate any secret that is ever exposed.

For a production system, replace the single-admin cookie auth with ASP.NET Core Identity or an SSO
provider, and store the admin password as a hash rather than an environment value.

## Tests

```bash
dotnet test --project LeadAnalytics.UnitTests/LeadAnalytics.UnitTests.csproj --no-build
dotnet test --project LeadAnalytics.IntegrationTests/LeadAnalytics.IntegrationTests.csproj --no-build

cd LeadAnalytics.Web
npm run lint
npm run test
npm run test:coverage
npm run build
```

- Unit tests cover result/error primitives, date-range resolution (all six periods), trend
  bucketing, webhook parsing, query validation, options validation, lock exclusivity, and Bitrix v3 response mapping.
- Integration tests boot the real API with `WebApplicationFactory`, a real PostgreSQL Testcontainer,
  and a stub Bitrix24 client. They cover auth, leads (search across name/phone/email, every filter,
  sorting, pagination, details), dashboard, webhook idempotency/update/delete, sync, sync status,
  full-sync reconciliation, invalid sync modes, and unexpected sync failures.
- Frontend tests use Vitest + React Testing Library: 66 tests across API handling, auth, dashboard,
  date filters, lead filters/table/details, routing chrome, charts, admin sync, leads refresh, and
  both pages.
- Browser E2E uses Playwright: 12 tests covering login, invalid login, logout, dashboard metrics and
  periods, custom range, refresh, admin sync, lead search/filter/sort/pagination, leads refresh,
  details, and mobile layout.
- Current suite: **38 unit + 33 integration + 66 frontend + 12 E2E tests**. Frontend coverage is
  enforced at 75% statements/lines, 70% branches/functions; current coverage is 92.4% statements / 93.0% lines.

## Frontend

- Login page with the same admin credentials as the API.
- Dashboard: period presets/custom range, KPI cards, trend, source donut, status bars, rep performance.
- Leads: server-side search, status/source/assignee filters (including unassigned), sorting, pagination, details drawer.
- Responsive: desktop sidebar/table, mobile header/cards.
- The API client uses `credentials: 'include'`; keep the frontend same-origin with the API for cookies.
- `npm run lint`, `npm run test`, `npm run test:coverage`, and `npm run build` pass.
- Playwright E2E is committed under `e2e/`. It requires the local Docker stack and demo data:
  ```bash
  docker compose up -d
  cd LeadAnalytics.Web
  npx playwright install chromium
  npm run test:e2e
  ```
  It reads `E2E_USERNAME`/`E2E_PASSWORD`, falling back to the root `.env`. The suite logs in three
  times; wait a minute between rapid reruns or raise `RateLimit:LoginPermitLimit` locally if needed.

## Key decisions

See [DECISIONS.md](DECISIONS.md) for the longer rationale. The short version:

- Mirrored the existing FalkElTawfik Clean Architecture/CQRS structure instead of a simpler CRUD layout.
- PostgreSQL only, with EF Core migrations and Testcontainers for fidelity.
- Both webhooks and polling, because webhook delivery is not guaranteed and the brief allows either.
- REST 3.0 after enabling Classic CRM; the v2 fallback was removed from the client.
- Dashboard date boundaries use the business timezone, not UTC or browser-local time.
- Server-side filtering/sorting/pagination; the table never downloads the full lead set.
- Aggregate dashboard endpoint instead of five separate metric endpoints, for a consistent snapshot.
- Cookie auth covers the admin dashboard and admin sync; only the Bitrix webhook uses its application token.
- UTC `DateTime` internally, parsed once from Bitrix offsets; `DateOnly` for calendar filters.
- A small `IAdminAuthService` owns validation and cookie sign-in/out; `LoginCommand`/`LogoutCommand` keep the endpoints thin.
- Configuration fails fast at startup for an invalid Bitrix URL or analytics timezone.
- Sync and lead-write locks are process-local and explicitly ordered; multi-instance deployment
  needs a distributed or database advisory lock.
- React/Vite frontend, same-origin cookie auth, TanStack Query for server state, Recharts for charts.

## Current status

Backend/API and the React dashboard are implemented and verified end-to-end against the real
Bitrix24 portal. The local demo has 10 fictional `LA Demo` leads assigned to the admin only.
The monorepo production image and manual Render Web Service configuration are ready and verified
locally. The live Render deployment, final outbound webhook URL, and submission package remain.
