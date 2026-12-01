# Technical Decisions

## 1. Mirror the existing Clean Architecture structure

The API follows the same five-project layout, custom CQRS abstractions, `Result`/`Error` model,
Minimal API `IEndpoint` convention, Scrutor decorators, and FluentValidation patterns used in the
existing FalkElTawfik project. This keeps the assessment codebase familiar, reviewable, and
consistent with the referenced architecture instead of introducing a second style.

Trade-off: a small assessment could be built with fewer projects. The explicit layering is
intentional because the task asks for clean backend architecture and the reference structure was a
hard requirement.

## 2. PostgreSQL only

PostgreSQL is the single database. EF Core migrations are PostgreSQL-targeted, integration tests use
a real PostgreSQL Testcontainer, and no provider-specific behavior is hidden behind an in-memory
database. The local Docker Compose setup mirrors the reference project's API + database + Seq
pattern.

## 3. REST 3.0 with Classic CRM

Bitrix24 defaults to **Simple CRM** (deals only). In that mode `crm.lead.isenabled` is `false` and
REST 3.0 lead methods return `403`, while the classic v2 API retains legacy compatibility behavior.
That caused the initial confusion: v2 appeared to work while the portal was not actually configured
for Leads.

After switching the portal to **Classic CRM** (Leads + Deals), v3 `crm.lead.list` and
`crm.lead.get` work and return related status/source/assignee objects in one response. The client
therefore defaults to `V3`; `V2` is retained as a fallback for portals that do not support REST 3.0.

## 4. Webhooks plus polling

Both synchronization mechanisms are implemented:

- Outbound webhooks for near-real-time create/update/delete events.
- Incremental polling every five minutes as a recovery path for missed or failed events.

Webhook payloads contain only the lead ID, so the handler always fetches the full record through the
REST API. Polling is the fallback when outbound webhooks are unavailable, which is useful on trial
portals and keeps the application correct even if the public handler is temporarily unreachable.

## 5. Idempotent upserts and soft deletes

`BitrixId` has a unique index and is the idempotency key. Webhook retries and overlapping sync pages
therefore update the same row instead of creating duplicates. Incoming records older than the stored
`UpdatedAtUtc` are ignored so delayed events cannot overwrite newer data.

Deletes are soft (`IsDeleted`, `DeletedAtUtc`) so historical information is retained while current
analytics exclude deleted leads. A successful full sync also reconciles local rows that no longer
exist in Bitrix.

## 6. Dashboard semantics

- **Total Leads** is all non-deleted leads in the local database.
- **New Leads** is leads created inside the selected range.
- Status, source, and assignee breakdowns use leads created inside the selected range.
- The trend uses the same creation-date range and selects hourly/daily/weekly/monthly buckets
  automatically.
- The previous equivalent range powers the change percentage on the New Leads card.

These definitions are explicit because the brief distinguishes Total and New Leads but does not
define their relationship.

## 7. Business timezone, UTC storage

All timestamps are stored as UTC `DateTime` (`Kind = Utc`). Bitrix returns ISO timestamps with an
offset; the HTTP adapter parses that offset once and converts with `.UtcDateTime`, so no
`DateTimeOffset`/offset ambiguity leaks into the domain or API. `DateOnly` represents dashboard
calendar dates.

Calendar filters such as Today, This Month, and Last Month are interpreted in
`ANALYTICS_TIMEZONE` (default `Africa/Cairo`) so a dashboard user sees the boundaries of their
business day, not UTC or browser-local boundaries. DST transitions are handled by `TimeZoneInfo`
when converting local date starts to UTC. The frontend receives UTC values and localizes them for
display.

## 8. Offset pagination for the leads table

The reference project uses cursor pagination for public catalogs. The leads table needs page
numbers, total counts, and sorting by arbitrary columns, so it uses offset pagination with a capped
page size and whitelisted sort fields. This is a deliberate deviation; it keeps the table contract
simple and still performs well at the assessment's data volume.

## 9. Single-admin cookie authentication

The brief does not require a user system, but the dashboard exposes personal lead data. A single
admin account from environment variables, cookie authentication, and per-IP login rate limiting
provide a reasonable protection boundary without adding ASP.NET Core Identity and a user database.

Cookie sign-in and sign-out live in `IAdminAuthService`: an Application abstraction with an
Infrastructure implementation. `LoginCommand` and `LogoutCommand` call it, so the API endpoints
remain thin and consistent. The service owns credential validation, the claims, cookie scheme, and
expiry. There is no role claim because no endpoint uses role-based authorization.

The Bitrix webhook is the only Bitrix-facing endpoint; it uses the outbound application token. Admin
sync is cookie-authenticated at `GET /sync/status` and `POST /sync?mode=...`. The separate
integration API key and external sync endpoint were removed because polling and the admin sync action
cover the application's needs. For a production system the admin password should be hashed or
replaced with Identity/SSO.

## 10. Integration tests use real PostgreSQL, not mocks for persistence

`WebApplicationFactory` boots the real API, EF Core runs real migrations against a PostgreSQL
Testcontainer, and Respawn resets data between tests. Only the external Bitrix24 HTTP boundary is
stubbed. This catches mapping, migration, SQL translation, cookie, and HTTP contract issues that
in-memory tests would miss.

## 11. Local Docker Compose follows the reference layering

The local setup uses a base `docker-compose.yml` plus `docker-compose.override.yml`, with the API,
PostgreSQL, and Seq. Redis was omitted because this application has no cache or queue requirement.
Ports and volume names are offset from the reference project so both can run at the same time.

## 12. Frontend architecture

The dashboard is React 19 + Vite + TypeScript, with Tailwind CSS v4, Recharts, TanStack Query, and
React Router. It is kept as a separate app under `LeadAnalytics.Web/` rather than coupled to the
.NET solution.

- TanStack Query owns server state; there is no global client-state library.
- The auth provider derives the user from the `/auth/me` query and keeps a signed-out sentinel on
  logout/401 so the route guard does not remain pending.
- The Vite proxy keeps the API same-origin, so the HttpOnly cookie works without cross-site CORS.
- Charts are deterministic (animations disabled) and the dashboard uses one aggregate response.
- Leads filtering/sorting/pagination remains server-side; the table never downloads the full set.

Frontend behavior is covered by 66 Vitest + React Testing Library tests with enforced coverage
thresholds, plus a committed 12-test Playwright E2E suite. The E2E suite runs against the local
Docker API with demo data and covers login/logout, dashboard periods and charts, admin sync,
lead search/filter/sorting/pagination, refresh, details, and the mobile layout.

Production stays in the same monorepo but uses a separate `Dockerfile.production`; the React build
is served from the API `wwwroot`. Local development keeps using Vite and `docker compose`, so the
two workflows do not depend on each other. The Render web service uses the production image and
Neon PostgreSQL; `render.env` is a gitignored reference file because Render does not read it
automatically.

## 13. Process-local synchronization locks

`BitrixSyncLock` prevents overlapping full/incremental syncs. `LeadWriteLock` serializes lead
mutations between webhook and sync paths. The lock order is strictly sync lock → lead write lock;
there is no reverse path, so there is no circular wait. Both are process-local and fit the current
single-instance deployment. A multi-instance deployment must replace the sync lock with a
PostgreSQL advisory lock or a distributed lock, or run the background sync on exactly one instance.

Unexpected sync exceptions are rethrown after best-effort failure-state persistence; expected
Bitrix/API failures remain `Result` failures. This keeps debugging-visible exceptions out of the
normal failure channel.
