# Allocation History and Replenishment Preview

A web app for replenishment planners:

- **Run history**: a paged list of allocation runs, newest first.
- **Run review**: one run's gaps with shortfall, allocated and remaining units, and status (Filled / Partially filled / Unfilled). It has an "exceptions only" filter.
- **Replenishment preview**: works out which warehouse SKUs would be sent to fill a store's shortfall, following the 2-units-per-SKU and 85% breadth rules. It is a calculation only, so **nothing is saved**.

**Stack:** Angular 22 · ASP.NET Core (.NET 10) · EF Core 10 · PostgreSQL 17 (Docker) · ASP.NET Identity (cookie auth)

Screens, navigation, wireframes and the ER diagram are in [docs/design.md](docs/design.md).

---

## Prerequisites

| Tool | Version |
|---|---|
| .NET SDK | 10.0 |
| Node.js / npm | 22+ / 10+ (developed on Node 24, npm 11) |
| Docker Desktop | any recent version |

## Run it locally

```bash
# 1. Database (PostgreSQL on localhost:5434)
docker compose up -d

# 2. API on http://localhost:5071
#    In Development it applies the migrations and seeds the sample runs and demo users on startup.
cd api
dotnet run --project src/Replenishment.Api

# 3. Web app on http://localhost:4200 (a second terminal). /api calls are proxied to the API.
cd web
npm install
npm start
```

Open **http://localhost:4200** and sign in:

| Role | Email | Password | Can do |
|---|---|---|---|
| Admin | `admin@gmail.com` | `Admin123#` | Everything |
| Viewer | `viewer@gmail.com` | `Viewer123#` | Can sign in but gets "No access" (the API answers 403) |

These demo accounts exist **only in Development**. They are read from `appsettings.Development.json`,
and their passwords are stored in the database as ASP.NET Identity hashes.

### Applying migrations by hand

The API migrates automatically in Development. In any other environment, apply the migrations as a deployment step:

```bash
dotnet tool restore
cd api
dotnet ef database update --project src/Replenishment.Infrastructure --startup-project src/Replenishment.Api
```

## Tests

```bash
# Backend: domain + application unit tests and API integration tests (85 tests)
cd api
dotnet test

# Frontend: component tests with Vitest
cd web
npm test -- --watch=false
```

- **Domain tests** cover the gap rules (rounding up, several batches per gap, never below zero), the preview rules (both brief examples, the 2-per-SKU cap, exactly 85% breadth, earlier SKUs that are not in the warehouse list) and request validation.
- **API integration tests** run the real API in memory against a separate `replenishment_test` database, which is dropped and rebuilt from the migrations on each run. They cover:
  - 401 when signed out and 403 for the Viewer on every feature endpoint;
  - paging and its limits;
  - the R-102 review and the exceptions filter;
  - 404 for an unknown run;
  - preview validation;
  - login lockout;
  - correlation ids.

  Docker must be running. Set `REPLENISHMENT_TEST_CONNECTION` to use another database.
- **Frontend tests (13)**: the preview flow (form → API → result, and API field errors under the right field), the route guards (signed out → login with return URL, Viewer → no access), the session-expired interceptor, and the run history (paging, empty state) and run review (totals, not found) pages.

## API

All feature endpoints need the **Admin** role. Errors use the standard ProblemDetails JSON shape and include a `correlationId`.

| Method | Path | Notes |
|---|---|---|
| POST | `/api/auth/login` | Sets an HttpOnly, SameSite=Strict cookie. The account locks for 5 minutes after 5 wrong passwords. |
| POST | `/api/auth/logout` | |
| GET | `/api/auth/me` | 401 when the session has expired |
| GET | `/api/runs?page=1&pageSize=10` | Page size 1–50, default 10 |
| GET | `/api/runs/{runCode}?exceptionsOnly=true` | 404 for an unknown run |
| POST | `/api/preview` | 400 with every field error at once |
| GET | `/health` | No sign-in needed |

Example preview request (brief example "Breadth stops an unfinished gap"):

```http
POST /api/preview
Content-Type: application/json

{
  "remainingShortfall": 5,
  "earlierAllocations": [],
  "warehouseStock": [
    { "sku": "A", "units": 3 },
    { "sku": "B", "units": 3 },
    { "sku": "C", "units": 3 }
  ]
}
```

```json
{
  "newAllocations": [ { "sku": "A", "units": 1 }, { "sku": "B", "units": 1 }, { "sku": "C", "units": 1 } ],
  "totalNewUnits": 3,
  "unitsStillNeeded": 2,
  "stopReason": "BreadthLimit"
}
```

## Project structure

```
api/
  src/
    Replenishment.Domain          Entities and business rules (GapCalculator, PreviewCalculator, PreviewValidator). No dependencies.
    Replenishment.Application     Use cases (RunService, PreviewService) and the repository interface.
    Replenishment.Infrastructure  EF Core DbContext, repository, migrations, seed data, Identity stores.
    Replenishment.Api             Controllers, auth, ProblemDetails, correlation-id middleware, configuration.
  tests/                          Domain, Application and API integration tests.
web/                              Angular app (login, run history, run review, preview).
docs/design.md                    Screens, wireframes, ER diagram.
docker-compose.yml                Local PostgreSQL.
```

## Configuration per environment

| Setting | Development | Test (integration tests) | Production |
|---|---|---|---|
| Connection string | `appsettings.Development.json` | `replenishment_test` database (or `REPLENISHMENT_TEST_CONNECTION`) | `ConnectionStrings__Replenishment` environment variable. The API refuses to start without it. |
| Migrations | Applied on startup | Applied by the test fixture | `dotnet ef database update` as a deployment step |
| Demo users | Seeded | Separate test users | **None** |
| Auth cookie | HTTP allowed (localhost) | HTTPS only | HTTPS only |
| Logs | Readable single lines | Warnings only | JSON (with `CorrelationId` and `RunCode` fields) |

Logs never contain request bodies, SKUs, quantities or credentials.

If you copy `.env.example` to `.env` to change the database password, also update the connection string to match.

### Production build

```bash
cd web && npm run build                      # static files in web/dist/web, served behind the same origin as /api
cd api && dotnet publish src/Replenishment.Api -c Release -o out
```

## Assumptions

- **Gap totals:** the shortfall is rounded **up** to a whole unit (for example 2.3 → 3). A gap's batch units are summed and counted against the shortfall once. Remaining units never go below 0.
- **Status:** Filled = 0 remaining. Partially filled = some units allocated and some remaining. Unfilled = nothing allocated. **Exceptions** are the partially filled and unfilled gaps.
- **Review totals** always cover the whole run, even when the exceptions filter is on.
- **Preview:**
  - SKU codes are compared without regard to case (`b` and `B` are the same SKU) and duplicates are rejected.
  - Earlier allocations count towards both the 2-unit cap and the breadth rule, including SKUs that are not in the warehouse list.
  - New SKUs are chosen first, in priority order; repeats come only after that.
  - Exactly 85% breadth is allowed.
- **Run codes** are matched without regard to case (`r-102` finds R-102).
- **Roles:** only Admin may view runs or use the preview. A Viewer can sign in but sees "No access".
- **Sessions** expire after 30 minutes without activity (sliding). The UI then asks the user to sign in again and returns them to the page they were on.
