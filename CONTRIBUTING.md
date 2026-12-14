# Contributing

Thanks for looking. This is a small, deliberately complete .NET 10 +
Azure reference service. Contributions should preserve its main
property: it builds, tests and deploys the way the README claims.

## Build and test

```bash
docker compose up -d sql          # SQL Server for local runs
dotnet tool restore
dotnet run --project src/Api      # migrates and seeds on startup

dotnet test                       # everything
dotnet test tests/UnitTests       # no database needed
dotnet test tests/IntegrationTests
```

Integration tests use Testcontainers (real SQL Server). Without
Docker they are *skipped*, not failed; CI runs them for real.

Infrastructure changes:

```bash
az bicep build --file infra/main.bicep
az bicep lint  --file infra/main.bicep
```

## Ground rules

- **Dependencies point inward**: `Domain` → `Application` →
  `Infrastructure` → `Api`. Endpoints never reference `DbContext`;
  use cases depend on ports such as `ICustomerRepository`
  (see `docs/adr/0002-oidc-federation-and-inward-dependencies.md`).
- **No stored Azure credential.** Deployment authenticates with OIDC
  federation; do not add a client secret to workflows or config.
- Errors are RFC 9457 ProblemDetails; validation lives in the
  application layer (FluentValidation), not in endpoints.
- Match the existing style and shared settings in
  `Directory.Build.props`.

## Pull requests

- One logical change per PR, with a short description of what and why.
- Behaviour changes need tests: unit tests for domain/use cases,
  integration tests for HTTP-visible behaviour.
- CI (build, unit + integration tests, `bicep lint`) must pass.
- Significant design choices get an ADR in `docs/adr/` (see ADR 0001).

## Issues

Bug reports and ideas are welcome as GitHub issues. For security
problems, follow [SECURITY.md](SECURITY.md) instead of opening a
public issue.
