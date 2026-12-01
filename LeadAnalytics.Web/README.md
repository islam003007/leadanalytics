# LeadAnalytics.Web

React 19 + Vite + TypeScript dashboard for the LeadAnalytics API.

## Run

```bash
npm install
npm run dev
```

The Vite dev server proxies `/api` to `http://localhost:18081`, so the API must be running:

```bash
cd ..
docker compose up -d
```

Open http://localhost:5173 and sign in with the admin credentials from the root `.env`.

## Build / lint

```bash
npm run lint
npm run build
```

The production output is in `dist/`. Set `VITE_API_BASE_URL` if the API is served from a
different origin in production; the default is `/api/v1` (same-origin reverse proxy).

## Tests

```bash
npm run test           # Vitest + React Testing Library
npm run test:coverage  # enforce coverage thresholds
npm run test:e2e       # Playwright against the local Docker API
```

The E2E suite needs the API, PostgreSQL, the Vite dev server, and the demo leads. It reads
`E2E_USERNAME` / `E2E_PASSWORD` first, then falls back to `ADMIN_USERNAME` / `ADMIN_PASSWORD` in the
root `.env`. On Windows, Playwright can use the installed Chrome:

```bat
set PLAYWRIGHT_EXECUTABLE_PATH=C:\Program Files\Google\Chrome\Application\chrome.exe
npm run test:e2e
```

On Linux/CI, install the bundled browser once:

```bash
npx playwright install chromium
```

Playwright stores its authenticated state in `e2e/.auth/` and test artifacts in
`playwright-report/` and `test-results/`; all are ignored. The suite logs in three times, so wait a
minute between rapid reruns if the API login rate limit is low.

## Notes

- Keep the Vite proxy for local cookie auth. Cross-site deployment needs `SameSite=None; Secure`
  and credentialed CORS on the API.
- The frontend is not in Docker Compose yet.
