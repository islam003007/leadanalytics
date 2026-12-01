# Bitrix24 Lead Analytics Dashboard

A small analytics application that imports leads from Bitrix24 into PostgreSQL and exposes an
authenticated dashboard for monitoring lead volume, source, status, sales-representative performance,
and trends over time.

The application is a local read model: Bitrix24 remains the source of truth, while the dashboard
provides fast filtering, aggregation, and lead inspection.

## Stack

| Layer | Technology |
| --- | --- |
| API | .NET 10, ASP.NET Core Minimal API |
| Architecture | Clean Architecture, custom CQRS, `Result`/`Error`, FluentValidation |
| Database | PostgreSQL 17, EF Core 10, Npgsql |
| Bitrix24 | REST 3.0 with Classic CRM Leads |
| Frontend | React 19, Vite, TypeScript, Tailwind CSS v4, Recharts, TanStack Query |
| Auth | Cookie authentication, single admin, login rate limiting |
| Tests | xUnit v3, Testcontainers PostgreSQL, Vitest, React Testing Library, Playwright |

## Architecture

```text
LeadAnalytics.Api             Minimal API endpoints, cookie auth, OpenAPI, error handling
LeadAnalytics.Infrastructure  EF Core/Npgsql, Bitrix24 API client, sync, auth services
LeadAnalytics.Application     Queries, commands, validators, sync orchestration
LeadAnalytics.Domain          Lead and sync-state entities, constants, domain errors
LeadAnalytics.SharedKernel    Result/Error primitives
LeadAnalytics.Web             React dashboard, charts, leads table, details drawer
```

Dependencies point downward:

```text
Api → Infrastructure → Application → Domain → SharedKernel
```

Every endpoint implements `IEndpoint`; each use case keeps its query/command, response, validator,
and handler together. Scrutor registers handlers and applies logging and validation decorators.

## Features

### Dashboard

- Total leads
- New leads for the selected period
- Leads by status
- Leads by source
- Leads by sales representative
- Lead trend chart
- Period filters: Today, Last 7 Days, Last 30 Days, This Month, Last Month, Custom
- Trend bucketing: hourly for Today, daily for short ranges, weekly/monthly for long ranges

### Leads table

- Server-side search across name, phone, email, and company/contact fields
- Filter by status
- Filter by source
- Filter by sales representative, including unassigned
- Sorting
- Pagination
- Lead details drawer
- Responsive desktop table and mobile cards

## Bitrix24 integration

The portal must use **Classic CRM** with Leads enabled. The client uses REST 3.0 only; Simple CRM
does not expose leads, and v3 lead methods return `403` until Classic CRM is enabled.

The application supports both synchronization mechanisms:

- **Inbound REST webhook** with `crm` and `user` scopes to read lead data and reference names.
- **Outbound webhook events** for lead created, updated, and deleted events.
- **Incremental polling** every 5 minutes as the recovery path when webhook delivery fails.

The stored lead includes:

```text
Bitrix ID, title/name, phone, email, source, status,
assigned representative, created time, updated time
```

Duplicate and ordering handling:

- `BitrixId` is unique in PostgreSQL.
- Repeated webhook deliveries are idempotent.
- Out-of-order updates do not overwrite newer data.
- Full sync soft-deletes leads that no longer exist in Bitrix24.
- Invalid, oversized, unsupported, or token-mismatch webhooks are logged and acknowledged with
  `200`; processing failures return `500`. Polling is the final recovery path.

## Run locally

Requirements:

- .NET SDK 10
- Docker Desktop with Docker Compose
- A Bitrix24 portal with Classic CRM and REST API access

```bash
cp .env.example .env
# Fill in database, admin, Bitrix24, and analytics values.
# Values containing '$' must be single-quoted in .env.

docker compose up --build
```

| Service | URL |
| --- | --- |
| API | http://localhost:18081 |
| Swagger | http://localhost:18081/swagger |
| Health | http://localhost:18081/health |
| Seq | http://localhost:5342 |
| PostgreSQL | localhost:5433 |

Frontend:

```bash
cd LeadAnalytics.Web
npm install
npm run dev
```

The frontend runs at `http://localhost:5173` and proxies `/api` to the API so cookie authentication
stays same-origin.

Reset local data:

```bash
docker compose down -v
docker compose up --build
```

## API

Base route: `/api/v1`.

| Method | Route | Purpose |
| --- | --- | --- |
| `POST` | `/auth/login` | Admin login |
| `POST` | `/auth/logout` | Clear session |
| `GET` | `/auth/me` | Current admin |
| `GET` | `/leads` | Search, filter, sort, paginate |
| `GET` | `/leads/{id}` | Lead details |
| `GET` | `/leads/filter-options` | Filter dropdown values |
| `GET` | `/dashboard` | Totals, breakdowns, trend |
| `POST` | `/integrations/bitrix24/webhook` | Bitrix webhook |
| `POST` | `/sync` | Admin sync |
| `GET` | `/sync/status` | Sync status |
| `GET` | `/health` | Health check |

Dashboard periods use exact enum names:

```text
Today, Last7Days, Last30Days, ThisMonth, LastMonth, Custom
```

## Tests

```bash
dotnet test --project LeadAnalytics.UnitTests/LeadAnalytics.UnitTests.csproj --no-build
dotnet test --project LeadAnalytics.IntegrationTests/LeadAnalytics.IntegrationTests.csproj --no-build

cd LeadAnalytics.Web
npm run lint
npm run test
npm run test:coverage
npm run build
npm run test:e2e
```

Current suite:

```text
38 unit + 33 integration + 66 frontend + 12 E2E tests
```

Frontend E2E requires the local Docker API and demo data. Backend integration tests require Docker
for the PostgreSQL Testcontainer.

## Security

- Every dashboard and lead endpoint requires the admin cookie.
- Login is rate-limited per IP.
- The Bitrix inbound webhook URL is a secret and is not exposed to the browser.
- Outbound webhooks are verified against an application token.
- Secrets are supplied through environment variables; `.env` is ignored by Git and Docker.

## Key decisions

- PostgreSQL is the read model; dashboard queries never call Bitrix24 directly.
- UTC storage with a configurable business timezone for calendar boundaries.
- Cookie auth is practical for a single-admin assessment; production would use Identity or SSO.
- Server-side filtering, sorting, and pagination keep the table bounded.
- A single aggregate dashboard endpoint keeps one consistent snapshot.
- Both webhooks and polling are implemented because webhook delivery is not guaranteed.
- Process-local sync and lead-write locks prevent overlapping writes in the single-instance setup.

See [DECISIONS.md](DECISIONS.md) for the detailed rationale.
