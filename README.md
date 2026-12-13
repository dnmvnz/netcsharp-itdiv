# Binus Marketplace - Backend API

ASP.NET Core Web API (.NET 8, controller-based) with EF Core (SQL Server),
JWT bearer auth, and local image storage. This repository contains the **backend
half** of the project; the Razor Pages WebClient is built separately against
[`docs/API_CONTRACT.md`](docs/API_CONTRACT.md).

## Layout

```
BinusMarketplace/
  BinusMarketplace.sln
  BinusMarketplace.Api/        ASP.NET Core Web API (controllers, EF Core, JWT)
    Controllers/               Auth, Products, Comments, Notifications, Profile
    Data/AppDbContext.cs       EF Core DbContext
    Models/                    Entities + DTOs
    Services/                  JWT, image storage, DTO mapping
    wwwroot/uploads/           Uploaded images (served as static files)
    appsettings.json           Connection string, JWT, CORS
  database/schema.sql          Standalone T-SQL: DDL + seed (gradable deliverable)
  docs/ERD.md                  Entity-relationship diagram (mermaid)
  docs/API_CONTRACT.md         Full endpoint contract (the WebClient builds on this)
```

## Prerequisites

- .NET SDK 8.0+ (the project targets `net8.0`).
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`), bundled with Visual Studio or the
  "SQL Server Express LocalDB" installer. Any SQL Server instance works if you
  edit the connection string.

## Configuration

`BinusMarketplace.Api/appsettings.json`:
- `ConnectionStrings:DefaultConnection` -> `(localdb)\MSSQLLocalDB`, DB
  `BinusMarketplace`.
- `Jwt:Key` -> **change this secret before any real deployment** (must be >= 32 chars).
- `Cors:AllowedOrigins` -> add the WebClient origin(s).

## Run

```powershell
# from the repo root
dotnet restore
dotnet build BinusMarketplace.Api
dotnet run --project BinusMarketplace.Api
```

By default the API listens on `http://localhost:5000` / `https://localhost:7001`
(see `BinusMarketplace.Api/Properties/launchSettings.json`). In Development,
Swagger UI is at `/swagger`.

## Database setup - pick ONE

**Option A - run the SQL script (recommended; matches the gradable deliverable).**
Creates and seeds the DB on LocalDB:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -i database\schema.sql
```

**Option B - let EF Core create the schema at startup.** The app model matches
`schema.sql`. To have EF create the database automatically you can either add a
migration:

```powershell
dotnet tool install --global dotnet-ef   # once
dotnet ef migrations add InitialCreate --project BinusMarketplace.Api
dotnet ef database update --project BinusMarketplace.Api
```

or call `db.Database.EnsureCreated()` on startup. Note: `EnsureCreated` builds the
schema but does **not** load the seed data in `schema.sql`; use Option A if you
want the seed users/products.

## Seed logins

All seeded users share the password **`Password123`**:

| username | password |
|----------|----------|
| `alice`  | `Password123` |
| `budi`   | `Password123` |
| `citra`  | `Password123` |

Passwords are stored as BCrypt hashes; the plaintext above is only for testing.

## Key behaviors

- **Auth**: `POST /api/v1/auth/register`, `POST /api/v1/auth/login` (returns a JWT
  in the body). Protected endpoints require `Authorization: Bearer <token>`.
  The WebClient keeps the token in `localStorage`.
- **Brute force**: 5 failed logins on one account -> `429` for 15 minutes.
- **Images**: uploaded to `wwwroot/uploads`, served as static files; product JSON
  returns absolute URLs. `.jpg/.jpeg/.png` only; avatars <= 2MB.
- **Ownership**: edit / delete / mark-sold / per-image add-delete require the
  caller to own the product (else `403`).

See [`docs/API_CONTRACT.md`](docs/API_CONTRACT.md) for every endpoint and
[`docs/ERD.md`](docs/ERD.md) for the data model.

## Notes / limits

- The seed `ImagePath` values (`uploads/seed-*.jpg`) point at files that are not
  committed; the client falls back to a gray placeholder for missing images, per
  spec. Upload real images through the API to replace them.
- `schema.sql` is the source-of-truth DDL. If you change the EF model, update the
  script to match so they don't drift.
