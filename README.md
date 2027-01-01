# Pinissues — Time Out Pinball Companion Web App

Reference guide for **Iowa Pinball Association (IPA)** (`Pinissues`), an ASP.NET Core MVC web application built for **Time Out Pinball** to track machine issues, post high scores, view Iowa IFPA regional standings, and follow live/upcoming Match Play tournaments for local regulars.

---

## 1. Tech Stack & Project Structure

- **Framework:** ASP.NET Core MVC (.NET 11)
- **Database:** SQLite via Entity Framework Core (`AppDbContext`)
- **Frontend:** Razor Views + Bootstrap 5 + jQuery + DataTables
- **External Integrations:**
  - **IFPA API** (`IfpaService`, `IfpaPlayerCardService`) — Regional standings, player cards, player details, tournament results, and upcoming tournaments
  - **Match Play Events API** (`MatchplayService`) — User tournaments, active/planned events, tournament standings, and player ID discovery
- **Hosting & CI/CD:** Azure App Service (Linux/Windows) deployed via GitHub Actions on push to `main` (proxied through Cloudflare for custom domain HTTPS on `iowapinballassociation.com`)

### Key Files
- `Controllers/IssuesController.cs` — Machine issues CRUD, Admin PIN session unlock/lock, machine lineup management, cached photo serving, and SQLite `.zip`/`.db` backup & restore.
- `Controllers/HighScoresController.cs` — High scores CRUD, filtering by machine and player, ALL CAPS normalization, and admin editing.
- `Views/Issues/Index.cshtml` — Issues card grid, status/keyword/Pinformation filtering, bottom Report Issue form, Admin lineup manager, and Edit modal.
- `Views/HighScores/Index.cshtml` — High scores card grid, machine & player dropdown filters, bottom Submit High Score form, and Admin Edit modal.

---

## 2. Persistent Storage & File Paths (Local vs. Azure)

Azure App Service wipes the application deployment folder (`wwwroot` / `bin`) whenever a new GitHub Actions build deploys. All persistent data resolves dynamically outside the app folder based on the hosting environment:

| Environment | Base Data Directory | SQLite Database Path | Photo Uploads Directory |
| :--- | :--- | :--- | :--- |
| **Azure App Service** (`HOME` env var set) | `%HOME%/data` | `%HOME%/data/pinissues.db` | `%HOME%/data/uploads/` |
| **Local Development** | `<ProjectRoot>/App_Data` | `App_Data/pinissues.db` | `App_Data/uploads/` |

### Path Resolution Helper (`IssuesController.cs`)
```csharp
private static string GetDataDirectory()
{
    string? azureHome = Environment.GetEnvironmentVariable("HOME");
    string baseDir = !string.IsNullOrWhiteSpace(azureHome)
        ? Path.Combine(azureHome, "data")
        : Path.Combine(Directory.GetCurrentDirectory(), "App_Data");

    Directory.CreateDirectory(baseDir);
    return baseDir;
}
```

- Startup SQL in `Program.cs` idempotently ensures tables (`MachineIssues`, `PinballMachines`, `HighScores`, `TimeOutPlayers`) and columns (`MatchplayUserId`) exist on launch without requiring manual migrations on Azure.

---

## 3. Core Features & UI/UX Conventions

### 1. Machine Issues (`/issues`)
- **Card-First Layout:** Existing issues display at the top of the page so visitors immediately see current machine status, with the **Report Issue Form** (`#reportIssueCard`) placed below the grid and a `+ Report Issue` jump link at the top for quick mobile access.
- **Filtering & "Pinformation" Label:**
  - Supports status filters (`Open`, `Resolved`, `All`), keyword search, and a **Show Pinformation** toggle.
  - Stored in SQLite as `"Information"` to preserve compatibility with existing rows and sorting logic, while displaying in the UI as **Pinformation** on badges, filter switches, and category dropdowns.
  - Hidden by default on the Issues page until **Show Pinformation** is toggled on.
- **Custom Machines & Photo Handling:** Supports custom `"Other (not listed)..."` machine names, client-side `<canvas>` photo compression (`maxDimension = 1280px`, `0.8` JPEG quality) with `Optimizing photo...` / `Saving...` spinners, and `[ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Any)]` on `IssuesController.Photo`.

### 2. High Scores (`/HighScores`)
- **Card-First Layout:** Score cards display at the top with a `+ Submit High Score` jump link above the grid and the submission card (`#submitHighScoreCard`) below.
- **Dynamic Filters:**
  - **Filter by Machine (`ViewBag.ScoredMachines`):** Dropdown populated strictly from machines that have at least one score posted.
  - **Filter by Player (`#playerCardFilter`):** Live dropdown populated from distinct players who have posted high scores.
- **ALL CAPS Normalization:** Player names are enforced in uppercase both client-side (`text-uppercase` + input handler) and server-side (`.Trim().ToUpperInvariant()` in `Create` and `Edit`).
- **Admin Edit Modals:** Rendered once outside `@foreach` loops and populated dynamically via `data-*` attributes when clicking **Edit** on any card.

### 3. Iowa IFPA Rankings & Time Out Players (`/api/ifpa/region-rankings`)
- **Database-Backed Roster (`TimeOutPlayers`):** Automatically seeds the 13 Time Out regulars on first startup if the table is empty.
- **Full List vs. Time Out List Toggle:** Filters the DataTable by matching `IfpaId` or normalized player name against `TimeOutPlayers`.
- **Admin Player Management (`#adminPlayerCard`):**
  - Add or update players with optional **IFPA ID** and **Match Play User ID**.
  - Click any player badge or rankings table row while Admin is unlocked to prefill the edit form.
  - **Auto-Fill Match Play & IFPA IDs (`SyncMatchplayIds`):** Scans recent Match Play tournaments (`?includePlayers=true`) using linked seed accounts to populate missing `MatchplayUserId` (`claimedBy`) and `IfpaId` values automatically.

### 4. Time Out Match Play Live & Upcoming (`/api/ifpa/timeout-matchplay`)
- Queries Match Play (`status=started` and `status=planned`, cached for 60 seconds) in parallel for all Time Out players with a linked `MatchplayUserId`.
- Deduplicates tournaments where multiple Time Out players compete together, sorting **In Progress** events ahead of **Planned** events with clickable participant badges and links to internal standings (`/api/ifpa/matchplay-tournament/{id}`).

---

## 4. Admin Authentication & Backup / Restore Mechanics

Admin mode uses a shared session flag (`IssuesAdminUnlocked = "true"`) across **Issues**, **High Scores**, and **Iowa Rankings**, verified using constant-time comparison (`CryptographicOperations.FixedTimeEquals`) to prevent timing attacks.

- **Configuration Key:** `Issues:AdminPin`
  - **Local:** Set in `appsettings.Development.json` or User Secrets.
  - **Azure App Service:** Set in **Settings -> Environment variables -> App settings** as `Issues__AdminPin` (double underscore) or `Issues:AdminPin`.

SQLite runs in **Write-Ahead Logging (WAL)** mode by default in EF Core, meaning recent changes stay in `pinissues.db-wal` until checkpointed:

### Downloading a Full Backup (`GET /issues/backup-zip` & `GET /issues/backup`)
1. Runs `await _db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);");` so all recent transactions are merged into `pinissues.db`.
2. Packages `pinissues.db` and the entire `uploads/` photo folder into `pinissues-full-backup-yyyyMMdd-HHmm.zip` (or downloads standalone `pinissues-backup-yyyyMMdd-HHmm.db`).

### Restoring a Backup (`POST /issues/restore`)
1. **Format & Header Validation:** Accepts either a full `.zip` archive (extracting `pinissues.db` and `uploads/`) or a standalone `.db` file, confirming the SQLite file starts with the 16-byte SQLite 3 magic header (`SQLite format 3