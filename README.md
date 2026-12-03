# Product Catalog API

An ASP.NET Core Web API that manages products and their stock. It exposes REST endpoints for CRUD and
stock adjustments, stores data in SQL Server through EF Core (code-first migrations), and issues unique
six-digit product ids that stay unique when several instances of the API run side by side.

## Tech stack

- .NET 10, ASP.NET Core (controllers), Swagger UI
- Entity Framework Core 10 with SQL Server
- xUnit v3 and NSubstitute for tests

## Solution layout

| Project | Responsibility |
| --- | --- |
| `src/ProductCatalog.Domain` | `Product` entity, its invariants and domain exceptions. No dependencies. |
| `src/ProductCatalog.Application` | Use cases (`ProductService`), request/response contracts, and the `IProductRepository` / `IProductIdGenerator` ports. |
| `src/ProductCatalog.Infrastructure` | EF Core `DbContext`, **migrations**, repository and the sequence-backed id generator. |
| `src/ProductCatalog.Api` | Controllers, error handling, composition root. |
| `tests/ProductCatalog.UnitTests` | Unit tests for the domain, the service and the HTTP contract. |

Dependencies point inwards: `Api -> Infrastructure -> Application -> Domain`.

## Running locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A SQL Server instance. The default connection string targets **SQL Server LocalDB**
  (`(localdb)\MSSQLLocalDB`), which ships with Visual Studio on Windows.

### Start the API

```powershell
dotnet run --project src/ProductCatalog.Api
```

In the `Development` environment the API applies pending migrations at startup, so the `ProductCatalog`
database is created automatically on first run. Then open:

- Swagger UI: <http://localhost:5080/swagger>
- Ready-made requests: [`src/ProductCatalog.Api/ProductCatalog.Api.http`](src/ProductCatalog.Api/ProductCatalog.Api.http)

### Using a different SQL Server

Override the connection string with an environment variable (or `dotnet user-secrets`), for example
against SQL Server running in Docker:

```powershell
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=<your-strong-password>" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest

$env:ConnectionStrings__ProductCatalog = "Server=localhost,1433;Database=ProductCatalog;User Id=sa;Password=<your-strong-password>;TrustServerCertificate=True"
dotnet run --project src/ProductCatalog.Api
```

## Database migrations

The schema is created code-first; migrations live in `src/ProductCatalog.Infrastructure/Persistence/Migrations`.
The EF Core CLI is pinned as a local tool:

```powershell
dotnet tool restore

# Apply migrations explicitly (what a deployment pipeline should do)
dotnet ef database update --project src/ProductCatalog.Infrastructure --startup-project src/ProductCatalog.Api

# Add a migration after changing the model
dotnet ef migrations add <Name> --project src/ProductCatalog.Infrastructure --startup-project src/ProductCatalog.Api --output-dir Persistence/Migrations
```

Automatic migration at startup is controlled by `Database:ApplyMigrationsOnStartup`. It is enabled only in
`appsettings.Development.json`; in other environments migrations are expected to run as a release step.

## Endpoints

| Method | Route | Description | Success | Errors |
| --- | --- | --- | --- | --- |
| `POST` | `/api/products` | Create a product | `201` + `Location` | `400` |
| `GET` | `/api/products` | List all products with their available stock | `200` | |
| `GET` | `/api/products/{id}` | Get one product | `200` | `404` |
| `PUT` | `/api/products/{id}` | Replace a product's editable fields | `200` | `400`, `404` |
| `DELETE` | `/api/products/{id}` | Delete a product | `204` | `404` |
| `PUT` | `/api/products/decrement-stock/{id}/{quantity}` | Remove `quantity` from stock | `200` | `400`, `404`, `409` (not enough stock) |
| `PUT` | `/api/products/add-to-stock/{id}/{quantity}` | Add `quantity` to stock | `200` | `400`, `404`, `409` (stock limit) |

A product looks like this:

```json
{
  "id": 100000,
  "name": "Keyboard",
  "description": "Mechanical, tenkeyless",
  "price": 49.99,
  "stockAvailable": 10,
  "createdAt": "2026-12-03T10:26:00.46+00:00",
  "updatedAt": "2026-12-03T10:26:00.46+00:00"
}
```

`name`, `price` and `stockAvailable` are required when creating or replacing a product; `id`, `createdAt`
and `updatedAt` are assigned by the server. Errors are returned as
[RFC 9457 problem details](https://www.rfc-editor.org/rfc/rfc9457).

## Design notes

### Unique six-digit product ids across instances

Ids come from a SQL Server **sequence** (`ProductIdSequence`) defined in the EF Core model and created by
the migration. It starts at `100000`, is capped at `999999` and does not cycle.

- The database is the single source of truth, and `NEXT VALUE FOR` is atomic, so two instances can never
  receive the same id. No coordination between instances is needed.
- The primary key and a check constraint (`Id BETWEEN 100000 AND 999999`) back this up at the schema level.
- Ids are never reused: deleting a product or a failed insert leaves a gap. The range therefore allows
  900,000 products to be created over the lifetime of the database; once it is used up, creating a product
  fails with a logged `ProductIdRangeExhaustedException` rather than reissuing an id.

The generator sits behind `IProductIdGenerator`, so the strategy can be replaced without touching the
application logic.

### Stock changes under concurrency

`add-to-stock` and `decrement-stock` are each executed as one conditional `UPDATE` statement
(`... SET StockAvailable = StockAvailable - @quantity WHERE Id = @id AND StockAvailable >= @quantity`).
Concurrent requests, including ones handled by different instances, cannot lose an update or drive stock
below zero. A check constraint (`StockAvailable >= 0`) guards the invariant in the database as well.

## Tests

```powershell
dotnet test
```

The tests need no database:

- **Domain** - `Product` invariants (six-digit id, non-negative price and stock, field lengths).
- **Application** - `ProductService` behaviour with the repository and id generator substituted.
- **API** - routing, request validation and error mapping for all seven endpoints, run through the real
  ASP.NET Core pipeline in memory with the service substituted.

