# dotnet-azure-reference

A small .NET 10 + Azure reference service: minimal API, EF Core on SQL Server, Bicep infrastructure, and tests against SQL Server. GitHub Actions workflow files are included as examples, but Actions are currently disabled in this repository.

It shows the design and the local commands needed to reproduce the build, tests, and infrastructure validation. Azure deployment requires your own subscription and OIDC configuration.

## What is inside

| Concern | Choice |
|---|---|
| Runtime | .NET 10 (minimal APIs, `TypedResults`, ProblemDetails) |
| Data | EF Core 10 + SQL Server 2022, migrations and deterministic seeding |
| Layers | `Domain` → `Application` → `Infrastructure` → `Api`, dependencies point inward |
| Validation | FluentValidation, surfaced as RFC 9457 validation problems |
| Logging | Serilog (compact JSON), request logging |
| Telemetry | OpenTelemetry traces + metrics, OTLP exporter when configured |
| Health | `/health` (liveness) and `/health/ready` (SQL connectivity) |
| IaC | Bicep modules for App Service, SQL, Log Analytics, Application Insights |
| CI/CD examples | Workflow files for build, unit tests, Testcontainers integration tests, Bicep validation, and OIDC deploy; Actions are currently disabled in GitHub |
| Containers | Multi-stage Dockerfile, `docker compose` for SQL + API |

## Architecture

```mermaid
flowchart LR
    client([Client]) --> api

    subgraph api[Api - ASP.NET Core minimal API]
        direction TB
        ep[Customer endpoints<br/>ProblemDetails<br/>health checks]
        app[Application<br/>use cases + validation]
        dom[Domain<br/>Customer aggregate]
        infra[Infrastructure<br/>EF Core repositories]
    end

    api --> sql[(Azure SQL /<br/>SQL Server 2022)]
    api -. traces, metrics .-> otel[[OTLP collector]]
    api -. logs .-> appi[[Application Insights]]
```

The API never references `DbContext` directly. Use cases depend on `ICustomerRepository`, which lives in `Application`; EF Core is an implementation detail of `Infrastructure`.

## Quickstart

Five commands, Docker required for the database:

```bash
docker compose up -d sql
dotnet tool restore
dotnet run --project src/Api
curl http://localhost:5000/health/ready
curl "http://localhost:5000/api/customers?page=1&pageSize=10"
```

The API migrates and seeds itself on startup (`Database:AutoMigrate`, `Database:Seed`). OpenAPI is served at `/openapi/v1.json`.

Prefer everything in containers?

```bash
docker compose up --build
```

## API

| Method | Route | Notes |
|---|---|---|
| `GET` | `/api/customers?page=1&pageSize=20&search=acme` | Paginated, clamped to 100 items per page |
| `GET` | `/api/customers/{id}` | 404 as ProblemDetails when missing |
| `POST` | `/api/customers` | 201 + `Location`, 400 validation problem, 409 duplicate e-mail |
| `PUT` | `/api/customers/{id}` | Same validation rules as create |
| `DELETE` | `/api/customers/{id}` | 204 |
| `GET` | `/health`, `/health/ready` | Liveness and SQL readiness |

```bash
curl -i -X POST http://localhost:5000/api/customers \
  -H "Content-Type: application/json" \
  -d '{"name":"Acme Logistics","email":"ops@acme.example","company":"Acme"}'
```

A validation failure answers with a standard problem document:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": ["Email must be a valid address."]
  }
}
```

## Tests

```bash
dotnet restore
dotnet build --configuration Release
dotnet test                       # everything
dotnet test tests/UnitTests       # domain + use cases, no database
dotnet test tests/IntegrationTests
az bicep build --file infra/main.bicep --stdout > /dev/null
az bicep lint --file infra/main.bicep
```

- **Unit tests** cover invariants, pagination clamping, duplicate e-mail detection and validators (`xUnit` + `FluentAssertions`).
- **Integration tests** boot the real pipeline with `WebApplicationFactory` and a SQL Server container (`Testcontainers.MsSql`), then exercise CRUD, validation, conflicts and health endpoints over HTTP.

> No Docker on the machine? Integration tests are marked *skipped*, not failed, so `dotnet test` still gives a useful signal. The included workflow runs them when Actions are enabled; Actions are currently disabled in this repository.

## Infrastructure

```bash
az bicep build --file infra/main.bicep   # compile
az bicep lint  --file infra/main.bicep   # analyse
```

Deployment uses a user-assigned identity with **federated credentials**, so no client secret exists in GitHub:

1. Create an Entra app registration and a federated credential for `repo:bsallesp/dotnet-azure-reference:ref:refs/heads/main`.
2. Grant it `Contributor` on the target resource group.
3. Set repository variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP`, `AZURE_WEBAPP_NAME`.
4. Store the SQL admin password as the `SQL_ADMIN_PASSWORD` secret.
5. Run the **deploy** workflow.

`deploy.yml` requests `id-token: write` and never reads a stored credential.

## Design decisions worth arguing about

- **GUID v7 identifiers.** Time-ordered keys avoid the page splits you get with random GUIDs as a clustered key.
- **Repository behind an interface.** Costs a little ceremony; buys unit tests that never touch a database and keeps EF out of endpoints.
- **Validation in the application layer.** Same rules regardless of transport, and the endpoint stays a thin adapter.
- **Duplicate e-mail check plus unique index.** The index is the guarantee; the pre-check turns a 500 from a constraint violation into a 409.
- **OpenTelemetry instead of vendor SDKs.** The same code exports to Azure Monitor, Jaeger or nothing at all.
- **Serverless SQL in the sample.** Cheap to leave deployed, still real SQL Server semantics.

## Layout

```
src/
  Api/              endpoints, Program.cs, exception mapping
  Application/      use cases, DTOs, validators, ports
  Domain/           Customer aggregate, domain rules
  Infrastructure/   DbContext, configurations, repositories, migrations
tests/
  UnitTests/
  IntegrationTests/ WebApplicationFactory + Testcontainers
infra/
  main.bicep
  modules/{app-insights,sql,app-service}.bicep
  main.parameters.json
```

## License

MIT — see [LICENSE](LICENSE).
