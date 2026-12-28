[BUILD_NOTES.md](https://github.com/user-attachments/files/36944637/BUILD_NOTES.md)
# Pinissues — Architecture & Build Notes

Reference guide for **Time Out Pinball — Machine Issues & High Scores** (`Pinissues`), built with ASP.NET Core MVC (.NET 9), Entity Framework Core, SQLite, and deployed on Azure App Service.

---

## 1. Tech Stack & Project Structure

- **Framework:** ASP.NET Core MVC (`net9.0`)
- **Database:** SQLite via Entity Framework Core (`AppDbContext`)
- **Frontend:** Razor Views + Bootstrap 5 + jQuery
- **Hosting:** Azure App Service (Linux/Windows) via GitHub Actions on push to `main`

### Key Files
- `Controllers/IssuesController.cs` — Machine issues CRUD, Admin PIN session unlock/lock, machine lineup management, photo serving, and SQLite backup/restore.
- `Controllers/HighScoresController.cs` — High scores CRUD, filtering by machine, and admin editing.
- `Views/Issues/Index.cshtml` — Issues card grid, keyword/Pinformation filtering, bottom Report Issue form, Admin lineup manager, and Edit modal.
- `Views/HighScores/Index.cshtml` — High scores card grid, machine filter, bottom Submit High Score form, and Admin Edit modal.

---

## 2. Persistent Storage & File Paths (Local vs. Azure)

Azure App Service wipes the application deployment folder (`wwwroot` / `bin`) whenever a new GitHub Actions build deploys. All persistent data must live outside the app folder:

| Environment | Base Data Directory | SQLite Database Path | Uploaded Photos Directory |
| :--- | :--- | :--- | :--- |
| **Local Development** | `<ProjectRoot>/App_Data` | `App_Data/pinissues.db` | `App_Data/uploads/` |
| **Azure App Service** | `%HOME%/data` | `%HOME%/data/pinissues.db` | `%HOME%/data/uploads/` |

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

> **Note:** Uploaded photos are stored on disk under `uploads/` and referenced by filename (`PhotoFileName`) in SQLite. Restoring a `.db` backup restores database records, while image files remain in `uploads/`.

---

## 3. Admin Authentication & Configuration

- **Session Key:** `IssuesAdminUnlocked` (`"true"` when unlocked)
- **Comparison:** Constant-time comparison via `CryptographicOperations.FixedTimeEquals` to prevent timing attacks.
- **Configuration Key:** `Issues:AdminPin`
  - **Local:** Set in `appsettings.Development.json` (ensure valid JSON formatting).
  - **Azure App Service:** Set in **Settings -> Environment variables -> App settings** as `Issues__AdminPin` (double underscore) or `Issues:AdminPin`.

---

## 4. SQLite Backup & Restore Mechanics

SQLite runs in **Write-Ahead Logging (WAL)** mode by default in EF Core, meaning recent changes stay in `pinissues.db-wal` until checkpointed.

### Downloading a Backup (`GET /issues/backup`)
1. Runs `await _db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);");` so all recent transactions are merged into `pinissues.db`.
2. Reads `pinissues.db` bytes and returns `pinissues-backup-yyyyMMdd-HHmm.db`.

### Restoring a Backup (`POST /issues/restore`)
1. **Header Validation:** Confirms the uploaded file starts with the 16-byte SQLite 3 magic header (`SQLite format 3\0`).
2. **Release File Locks:** Calls `await _db.DisposeAsync();` and `SqliteConnection.ClearAllPools();` so Windows/Linux releases locks on `pinissues.db`.
3. **Safety Copy:** Saves a copy of the current live DB to `pinissues.db.pre-restore.bak`.
4. **WAL/SHM Cleanup:** Deletes `pinissues.db-wal` and `pinissues.db-shm` so SQLite does not replay stale transactions onto the restored database.
5. **Swap:** Copies the uploaded `.db` file over `pinissues.db`.

---

## 5. UI & UX Conventions

- **Card-First Layout:** Both `Views/Issues/Index.cshtml` and `Views/HighScores/Index.cshtml` display existing cards at the top of the page so visitors immediately see current issues and high scores, with submission forms placed below the grid (`#reportIssueCard` and `#submitHighScoreCard`).
- **Quick Jump Links:** Top header buttons (`+ Report Issue` and `+ Submit High Score`) scroll users directly down to the submission forms on mobile and desktop.
- **"Pinformation" Label:**
  - Stored in the database as `"Information"` to preserve compatibility with existing rows and sorting logic.
  - Displayed in the UI as **Pinformation** on badges, filter switches (`Show Pinformation`), and category dropdowns.
  - Hidden by default on the Issues page until the **Show Pinformation** switch is toggled on.
- **Admin Edit Modals:** Rendered once outside `@foreach` loops and populated dynamically via `data-*` attributes when clicking **Edit** on any card.

---

## 6. Deployment & Troubleshooting Checklist

### Deploying Updates
1. Commit changes in Visual Studio or terminal.
2. Push directly to `main` (`git push origin main`).
3. GitHub Actions automatically builds and deploys `net9.0` to Azure App Service.

### Common Issues & Fixes
- **`Access to the path 'bin\Debug\net9.0\Pinissues.exe' is denied`:** Stop any running IIS Express / Kestrel debug instance in Visual Studio (`Shift + F5`) or close open console windows locking the output folder before rebuilding.
- **`InvalidDataException` on `appsettings.Development.json`:** Validate JSON syntax (check for missing commas, unescaped backslashes in Windows paths, or trailing characters).
- **Custom Domain on Azure App Service:** Configure DNS `CNAME` / `TXT` verification records in GoDaddy pointing to your Azure App Service hostname.
