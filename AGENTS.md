# AGENTS.md

## Commands
- Build/verify: `dotnet build inventoryweb.csproj` — the only automated check. No tests, no lint, no CI.
- Tests: `dotnet test inventoryweb.sln` (xUnit project `inventoryweb.Tests/`, no DB required). The app csproj excludes `inventoryweb.Tests\**` from compilation — keep that exclusion, since any `.cs` folder under the repo root gets globbed into the web build otherwise.
- Run: `dotnet run` → http://localhost:8084 (per launchSettings.json; README's :5000 is stale). Needs a reachable MySQL 8.4 and a configured connection or it throws at startup.
- DB schema: load `database-setup.sql`. There are no EF migrations — `dotnet ef database update` won't create anything; `dbqueryfiles/*.sql` are historical dumps for reference only.

## Configuration
- Setting `DB_HOST` env var overrides `ConnectionStrings:DefaultConnection`; `SMTP_*` env vars are mapped to `Smtp:*`/`Email:*` config in Program.cs.
- Admin password lives in `runtime/authsettings.json` (dir from `RUNTIME_CONFIG_DIR`, default `{repo}/runtime/`, gitignored) so resets survive container redeploys.

## Architecture notes
- Single ASP.NET Core MVC app serving Razor admin views plus a REST API for a separate mobile client. Default route starts at `LoginController`; admin pages are gated by the `[AuthGuard]` session filter (note filename typo: `Filters/Authgaurd.cs`).
- Equipment categories are database-driven: a row in `type_peri` defines a type, each type gets its own table plus a `u{type}` unit-mapping table. Mapping tables are deliberately NOT registered in `AppDbContext` — query them with raw SQL (see `UnitController`/`ActionController`). Adding a category is SQL work, not C# code.
- `ReservationChecker.Start()` in Program.cs is an hourly background loop that expires 7-day-old reservations; its errors go to `reservation_error.txt`, not console logs.
- `borrowlist.quantity` is re-synced by counting available items (`status_id = 2`) after add/edit/delete/status-change — preserve that sync when touching inventory mutations.
- Target framework is net10.0 but EF Core/Pomelo packages are v8 — intentional mix, don't bump casually.
- `AiController` serves a read-only agent data API under `api/ai/*`; every call requires an `X-API-Key` header matching the `AI_API_KEY` env var and fails closed (503) when it's unset. Its auth guard and SQL helpers are unit-tested in `inventoryweb.Tests/AiControllerTests.cs`.

## Deployment
- Production runs on a Linux host via Docker Compose: nginx (:80, exposed at `$APP_PORT`) → app (internal :8084) → mysql 8.4. Requires `.env` copied from `.env.example`.
- `./deploy.sh` builds the image, waits for all three health checks, and auto-rolls back to the previous image tag on failure. `./rollback.sh` restores manually; `./backup-db.sh` dumps MySQL via docker exec.

## Git gotchas
- A few `bin/` and `obj/` files are committed despite .gitignore, so builds show phantom modifications under `obj/` in git status — leave them out of commits.
- Work happens on ad-hoc branches off `main` (many stale remote branches exist); don't assume branch names map to features.
