# .NET Clean API Starter

A production-style **ASP.NET Core 8 Web API** starter built with clean-architecture layering — JWT authentication, Swagger/OpenAPI, Entity Framework Core, Redis distributed caching with the cache-aside pattern, and centralised error handling.

Built by [Abhishek Rana (Avi)](https://github.com/avi-dotnet), Senior .NET Full-Stack Developer, as a reference for how I structure enterprise APIs.

## Features

- **Clean architecture** — Api / Application / Domain / Infrastructure layers with inward-only dependencies
- **JWT bearer authentication** — read endpoints are public, writes require a valid token
- **Swagger / OpenAPI** with bearer-token support in the UI
- **EF Core + SQL Server** data access (swap the provider in one line for local dev)
- **Redis distributed cache** using the cache-aside pattern in the service layer, with automatic in-memory fallback when Redis is not configured
- **Global exception middleware** returning consistent RFC 7807-style problem responses
- **DTOs** at the API boundary — domain entities never leak over the wire

## Architecture

```mermaid
flowchart LR
    Client -->|HTTPS + JWT| Api[CleanApi.Api<br/>Controllers · Middleware · Swagger]
    Api --> App[CleanApi.Application<br/>DTOs · Services · Cache-Aside]
    App --> Domain[CleanApi.Domain<br/>Entities · Rules]
    App --> Infra[CleanApi.Infrastructure<br/>EF Core DbContext]
    Infra --> SQL[(SQL Server)]
    App --> Cache[(Redis / In-Memory Cache)]
```

| Layer | Responsibility |
|---|---|
| `CleanApi.Api` | HTTP surface: controllers, auth, Swagger, exception middleware, composition root (`Program.cs`) |
| `CleanApi.Application` | Use-case services and DTOs; owns the cache-aside logic |
| `CleanApi.Domain` | Entities and domain rules; no framework dependencies |
| `CleanApi.Infrastructure` | EF Core `DbContext` and persistence configuration |

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (LocalDB, Docker, or any instance) — or swap in the EF Core InMemory/SQLite provider for a quick look
- Redis (optional — the API falls back to in-memory distributed cache when no Redis connection string is set)

### Run

```bash
git clone https://github.com/avi-dotnet/dotnet-clean-api-starter.git
cd dotnet-clean-api-starter
dotnet build src/CleanApi.Api
dotnet run --project src/CleanApi.Api
```

Then open `https://localhost:5001/swagger` (port may vary — check the console output).

### Configuration

Settings live in `src/CleanApi.Api/appsettings.json`. Replace the placeholders before running against real infrastructure:

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `ConnectionStrings:Redis` | Redis connection string (leave empty for in-memory fallback) |
| `Jwt:Issuer` / `Jwt:Audience` / `Jwt:Key` | JWT validation settings — use a long random key, stored in user-secrets or environment variables in real deployments |

## Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/products` | — | List all products (cached) |
| `GET` | `/api/products/{id}` | — | Get one product by id (cached) |
| `POST` | `/api/products` | JWT | Create a product |
| `PUT` | `/api/products/{id}` | JWT | Update a product |
| `DELETE` | `/api/products/{id}` | JWT | Delete a product |

## Cache-Aside Pattern

`ProductService` reads through `IDistributedCache` first; on a miss it loads from EF Core and populates the cache with a short absolute expiration. Writes invalidate the affected cache keys so reads never serve stale data after an update.

## Tech Stack

C# · ASP.NET Core 8 · Entity Framework Core · SQL Server · Redis · JWT · Swagger (Swashbuckle)

## License

MIT — see [LICENSE](LICENSE).
