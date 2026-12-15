# Multi-Tenant ASP.NET Core Web API

A multi-tenant REST API on .NET 10 where each request is resolved to a tenant, and each tenant can either share a database with others or have a database of its own. Tenants also sign their own JWTs, so a token issued for one tenant cannot be used against another.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![EF Core 10](https://img.shields.io/badge/EF%20Core-10-512BD4)

## How multi-tenancy works

```mermaid
sequenceDiagram
    participant C as Client
    participant API as MultiTenant.Api
    participant TS as TenantService
    participant DB as Tenant database
    C->>API: GET /v1/products<br/>Tenant: alpha
    API->>TS: resolve "alpha" from the Tenant header
    TS-->>API: tenant settings (connection string, provider, signing key)
    API->>DB: ApplicationDbContext connects to alpha's database
    DB-->>API: rows
    API-->>C: 200 paged response
```

1. **Resolution.** `TenantService` reads the `Tenant` request header (or the `tenant` query string for health checks) and looks the tenant up in `TenantSettings`. Unknown tenants are rejected.
2. **Data.** `ApplicationDbContext` picks the tenant's connection string in `OnConfiguring`. A tenant with no connection string falls back to the shared default database; entities that implement `ITenantable` are stamped with the tenant ID when saved.
3. **Identity.** Each tenant has its own signing key. Tokens are issued with the tenant ID as the key ID, and the JWT bearer handler resolves the signing key per tenant. A `Tenant` authorization policy checks that the token's tenant claim matches the request's tenant.
4. **Migrations.** On start-up, EF Core migrations are applied to every tenant database.

Strategies such as subdomain, query string or claims-based resolution would slot into `TenantService` without touching the rest of the code.

## Solution layout

| Project | Responsibility |
|---|---|
| `MultiTenant.Api` | Controllers, request/response models and validators. `Program.cs` is a few lines because setup lives in ApiCore. |
| `MultiTenant.ApiCore` | Reusable API plumbing: authentication, tenant authorization, API versioning, Swagger, FluentValidation, Serilog, exception handling middleware and health checks. |
| `MultiTenant.Core` | Entities, DTOs, interfaces, settings and response envelopes (`ListResponse`, `Pagination`). |
| `MultiTenant.Infrastructure` | EF Core `ApplicationDbContext`, migrations, and the tenant, identity and product services. |
| `tests/MultiTenant.UnitTests` | NUnit and Moq tests for tenant resolution. |
| `tests/MultiTenant.IntegrationTests` | `WebApplicationFactory` tests with an in-memory database. |

## Features

- Per-tenant database or shared database, chosen by configuration
- Per-tenant JWT signing keys, refresh tokens and ASP.NET Core Identity
- URL-based API versioning (`/v1/...`) with a Swagger document per version
- Request validation with FluentValidation, returned as RFC 9110 problem details
- Opaque public IDs with Hashids, so database keys are never exposed
- Paged list responses
- Database health checks per tenant (`/_health?tenant={id}` and `/_health/json?tenant={id}`)
- Structured logging with Serilog

## Tech stack

.NET 10, ASP.NET Core Web API, Entity Framework Core 10 (SQL Server), ASP.NET Core Identity, JWT bearer authentication, Asp.Versioning, Swashbuckle (OpenAPI 3), FluentValidation, Serilog, Hashids, NUnit 4, Moq.

## Running locally

Prerequisites: the [.NET 10 SDK](https://dotnet.microsoft.com/download) and SQL Server. SQL Server LocalDB, which comes with Visual Studio, is enough.

Tenants are configured in `TenantSettings`. Keep them out of source control with user secrets:

```bash
cd src/MultiTenant.Api
dotnet user-secrets set "TenantSettings:Defaults:DBProvider" "mssql"
dotnet user-secrets set "TenantSettings:Defaults:ConnectionString" "Server=(localdb)\\MSSQLLocalDB;Database=MultiTenant_Shared;Trusted_Connection=True;TrustServerCertificate=True"

# alpha uses the shared database
dotnet user-secrets set "TenantSettings:Tenants:0:Id" "alpha"
dotnet user-secrets set "TenantSettings:Tenants:0:Name" "Alpha"
dotnet user-secrets set "TenantSettings:Tenants:0:DBProvider" "mssql"
dotnet user-secrets set "TenantSettings:Tenants:0:SecretKey" "<at least 32 random characters>"

# beta has its own database
dotnet user-secrets set "TenantSettings:Tenants:1:Id" "beta"
dotnet user-secrets set "TenantSettings:Tenants:1:Name" "Beta"
dotnet user-secrets set "TenantSettings:Tenants:1:DBProvider" "mssql"
dotnet user-secrets set "TenantSettings:Tenants:1:ConnectionString" "Server=(localdb)\\MSSQLLocalDB;Database=MultiTenant_Beta;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "TenantSettings:Tenants:1:SecretKey" "<a different 32+ character key>"
```

Then run the API. Databases are created and migrated on start-up:

```bash
dotnet run --project src/MultiTenant.Api --launch-profile https
```

Swagger UI is served at the root: https://localhost:7278. Add the `Tenant` header to each request.

Run the tests:

```bash
dotnet test
```

## API

All endpoints need a `Tenant` header.

| Method | Route | Description |
|---|---|---|
| `POST` | `/v1/identity/register` | Register a user in the tenant and return a JWT and refresh token |
| `POST` | `/v1/identity/login` | Log in and return a JWT and refresh token |
| `POST` | `/v1/identity/refresh` | Exchange a refresh token for a new JWT |
| `GET` | `/v1/products` | Paged list of products |
| `GET` | `/v1/products/{id}` | A single product by its public (Hashids) ID |
| `POST` | `/v1/products` | Create a product (name, description, rate, category ID) |

```bash
curl -k -X POST https://localhost:7278/v1/identity/register \
  -H "Tenant: alpha" -H "Content-Type: application/json" \
  -d '{"email":"jane@example.com","password":"Str0ng!Passw0rd"}'

curl -k https://localhost:7278/v1/products -H "Tenant: alpha"
```

## What I'd do next

- Add EF Core global query filters on `ITenantable` so tenants that share a database are isolated on reads as well as writes, and re-enable the `Tenant` authorization policy on the products controller.
- Move migrations out of service registration into a start-up step (or a deployment job), which also lets the integration tests run without SQL Server.
- Cache resolved tenants and load tenant settings from a store rather than configuration, so tenants can be added without a redeploy.
