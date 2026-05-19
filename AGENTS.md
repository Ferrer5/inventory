# inventoryweb — AGENTS.md

## Stack
- ASP.NET Core 10.0 MVC + Web API, C#, .NET SDK required
- MySQL (Pomelo.EntityFrameworkCore.MySql 8.0 + MySqlConnector 2.5)
- BCrypt.Net-Next for password hashing (no ASP.NET Identity, no JWT, no sessions)
- Frontend: jQuery + vanilla JS, Bootstrap (vendored in `wwwroot/lib/`), no npm/node build pipeline

## Build & Run
```powershell
dotnet build
dotnet run --launch-profile http   # listens on http://0.0.0.0:8084
```

## Database
- MySQL instance must be running at the connection string in `appsettings.json:ConnectionStrings:DefaultConnection`
- Schema is **not** auto-migrated by EF Core — tables must exist already; EF Core is used primarily for reads
- Many controllers bypass EF Core entirely and use raw `MySqlConnector` for writes
- To inspect schema: check `Data/AppDbContext.cs` for table/column mappings

## Auth
- Custom auth: `POST /api/auth/login`, `POST /api/auth/signup`, `POST /api/auth/update`
- Passwords hashed with BCrypt; no tokens returned (client stores nothing — re-login on each request)
- `GET /api/auth/sections` lists available year & sections from `yands` table

## Architecture
- **MVC pages**: `HomeController` serves Views from `Views/Home/` (Dashboard, FullList, Unit, Borrow, Import, Statistics)
- **API routes**: All other controllers are `[ApiController]` at `/api/<name>/...` (Auth, Borrow, Inventory, Unit, etc.)
- **Model typo**: directory is `Models/VeiwModels/` (not ViewModels) — preserve this if referencing paths
- **Background service**: `ReservationChecker.Start()` fires on startup; every hour it cancels borrows with `borrowstatus = 3` older than 7 days, restores quantity
- **Default route**: `{controller=Home}/{action=Dashboard}/{id?}`

## Borrow System Status Codes
| Code | Meaning         |
|------|-----------------|
| 1,5  | Active/borrowed |
| 2    | Returned        |
| 3    | Reserved        |
| 4    | Return pending  |
| 6    | Reserved (other)|

## Key Conventions
- All API controllers use raw `MySqlConnection` (injected via `IConfiguration`) for writes; `UnitController` and `InventoryController` also use `AppDbContext` for reads
- CORS: `AllowAll` policy applied globally (`AllowAnyOrigin/Method/Header`)
- HTTPS redirection is **commented out** — app runs on HTTP only
- Error handling: custom JSON exception handler + `UseDeveloperExceptionPage` always on
- `activity_log` table is used for audit trail via `LogActivity()` helper

## No Tests / No CI
- No test project, no test framework, no CI config — skip test-related commands
