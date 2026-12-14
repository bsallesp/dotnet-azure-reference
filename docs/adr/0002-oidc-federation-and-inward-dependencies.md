# 2. OIDC federation for deployment, dependencies point inward

Date: 2026-12-14

## Status

Accepted

## Context

A reference service is judged on whether it builds, tests and deploys
the way the README claims. Two failure modes are common in samples:
deployment that depends on a long-lived cloud credential pasted into CI
secrets, and layers that exist as folders while dependencies actually
point every which way.

## Decision

**Deployment authenticates with OIDC federation, never a stored
client secret.** GitHub Actions requests an ID token
(`id-token: write`); an Entra app registration with a federated
credential scoped to
`repo:bsallesp/dotnet-azure-reference:ref:refs/heads/main` exchanges
it for Azure access. The only stored secret is the SQL admin password,
which the database itself requires. Repository variables
(`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`,
`AZURE_RESOURCE_GROUP`, `AZURE_WEBAPP_NAME`) are identifiers, not
credentials.

**Dependencies point inward.** `Domain` knows nothing;
`Application` defines use cases, validators and ports
(e.g. `ICustomerRepository`); `Infrastructure` implements the ports
with EF Core; `Api` is a thin HTTP adapter. Endpoints never reference
`DbContext`.

## Consequences

- There is no Azure client secret to leak, rotate or expire; the
  federated credential only trusts tokens for this repository's
  `main` branch.
- Setup takes a few explicit steps (app registration, federated
  credential, role assignment), documented in the README instead of
  hidden behind a pasted secret.
- Unit tests exercise domain and use cases without a database;
  EF Core stays an implementation detail that can change without
  touching endpoints.
- The repository/interface ceremony is a real cost in a service this
  small. It is paid deliberately: demonstrating the boundary is part
  of what the sample is for.
