# DC-Recam

## Backend Structure

The backend layers structure:

- `CampSingle.Models` — entities, enums, and constants
- `CampSingle.DataAccess` — `ApplicationDbContext` and database configuration
- `CampSingle.Service` — services, DTOs, mappers, validators, and interfaces
- `CampSingle.Common` — shared exceptions, extensions, helpers, and utilities
- `CampSingle.Repository` — repository interfaces and implementations
- `CampSingle.API` — controllers, middleware, and application startup

The entity model follows the current database ERD. When the API starts, EF Core uses `EnsureCreated()` to create the PostgreSQL tables. This project currently does not use EF Core migrations.

## Start PostgreSQL on macOS

Make sure Docker Desktop is running.

Start PostgreSQL from the repository root:

```bash
./scripts/start-database.sh
```
