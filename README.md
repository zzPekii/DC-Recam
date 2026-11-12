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

## Start SQL Server and MongoDB on macOS

Make sure Docker Desktop is running.

Start SQL Server and MongoDB from the repository root:

```bash
./scripts/start-database.sh
```

Edit .env and set a local PostgreSQL password.

The compose file starts SQL Server at `localhost:1433` and MongoDB at `localhost:27017`.

To stop the databases:
```bash
docker compose down
```

## Start the Backend API

From the repository root:
```bash
dotnet run --project CampSingle.API/CampSingle.API.csproj
```

On the first API startup, the configured ApplicationDbContext creates the Identity and business tables in the SQL Server database `campsingle_db`.

To verify the tables:
```bash
docker exec -it campsingle-postgres \ psql -U postgres -d campsingle_db -c '\dt'
```
To build the complete solution:
```bash
dotnet build CampSingle.slnx
```

Run the test:
```bash
dotnet test CampSingle.slnx
```