# HotelStay.Api

Minimal .NET 8 API for SkyRoute Travel Platform - hotel search & booking.

Architecture:
- Minimal API (Program.cs)
- Provider abstraction `IHotelProvider` with `PremierStaysProvider`, `BudgetNestsProvider`, `BoutiqueCollectionProvider`
- In-memory booking store
- Rate limiting, caching, Swagger, global exception handler

Testing:
- xUnit project `HotelStay.Tests` with basic provider tests.

Copilot usage: initial project scaffold and provider stubs implemented via Copilot-like assistant.

Optional: to use SQLite instead of in-memory, set connection string in `appsettings.json` or environment variable `ConnectionStrings__HotelStaySqlite` to `Data Source=hotelstay.db` before running.

To add migrations and use SQLite:

1. Install EF tools (if not installed): `dotnet tool install --global dotnet-ef`
2. Add migration: `dotnet ef migrations add InitialCreate --project HotelStay.Api --startup-project HotelStay.Api`
3. Update database: `dotnet ef database update --project HotelStay.Api --startup-project HotelStay.Api`

The app will also call `EnsureCreated()` automatically when started.

Setup scripts and Docker
 - Windows PowerShell: `setup.ps1` (runs restore, build, migrations, tests, run)
 - Unix Bash: `setup.sh` (same)
 - Docker: a `Dockerfile` and `docker-compose.yml` are provided. Use `docker-compose up --build` to run the API in a container (SQLite DB persisted under Docker volume).
