using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pinissues.Data;
using Pinissues.Models;

namespace Pinissues.Controllers;

[Route("issues")]
public class IssuesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private const string AdminSessionKey = "IssuesAdminUnlocked";

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private static readonly HashSet<string> AllowedCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Information", "Low", "Medium", "High"
    };

    public IssuesController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private bool IsAdmin() => HttpContext.Session.GetString(AdminSessionKey) == "true";

    private static string GetDataDirectory()
    {
        string? azureHome = Environment.GetEnvironmentVariable("HOME");
        string dataDir = !string.IsNullOrWhiteSpace(azureHome)
            ? Path.Combine(azureHome, "data")
            : Path.Combine(Directory.GetCurrentDirectory(), "App_Data");

        Directory.CreateDirectory(dataDir);
        return dataDir;
    }

    private static string GetUploadsDirectory()
    {
        string uploadsDir = Path.Combine(GetDataDirectory(), "uploads");
        Directory.CreateDirectory(uploadsDir);
        return uploadsDir;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string status = "Open")
    {
        var query = _db.MachineIssues.AsQueryable();

        if (!string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(i => i.Status == status);
        }

        ViewBag.Machines = await _db.Machines
            .OrderBy(m => m.Name)
            .ToListAsync();

        ViewBag.SelectedStatus = status;
        ViewBag.IsAdmin = IsAdmin();

        var issues = await query
            .OrderBy(i =>
                i.Category == "High" ? 1 :
                i.Category == "Medium" ? 2 :
                i.Category == "Low" ? 3 :
                i.Category == "Information" ? 4 : 5)
            .ThenByDescending(i => i.ReportedAt)
            .ToListAsync();

        return View(issues);
    }

    [HttpGet("photo/{fileName}")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Any)]
    public IActionResult Photo(string fileName)
    {
        string safeName = Path.GetFileName(fileName);
        string fullPath = Path.Combine(GetUploadsDirectory(), safeName);

        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        string contentType = Path.GetExtension(safeName).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "image/jpeg"
        };

        return PhysicalFile(fullPath, contentType);
    }

    [HttpPost("machines/add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMachine(string name)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        string trimmed = (name ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(trimmed))
        {
            bool exists = await _db.Machines
                .AnyAsync(m => m.Name.ToLower() == trimmed.ToLower());

            if (!exists)
            {
                _db.Machines.Add(new PinballMachine { Name = trimmed });
                await _db.SaveChangesAsync();
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("machines/delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMachine(int id)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var machine = await _db.Machines.FindAsync(id);
        if (machine is not null)
        {
            _db.Machines.Remove(machine);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("unlock")]
    [ValidateAntiForgeryToken]
    public IActionResult Unlock(string pin)
    {
        string expectedPin = _config["Issues:AdminPin"] ?? string.Empty;

        if (!string.IsNullOrEmpty(expectedPin) && !string.IsNullOrEmpty(pin))
        {
            byte[] expectedBytes = Encoding.UTF8.GetBytes(expectedPin);
            byte[] actualBytes = Encoding.UTF8.GetBytes(pin.Trim());

            if (expectedBytes.Length == actualBytes.Length &&
                CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
            {
                HttpContext.Session.SetString(AdminSessionKey, "true");
                return RedirectToAction(nameof(Index));
            }
        }

        TempData["PinError"] = "Invalid Admin PIN.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("lock")]
    [ValidateAntiForgeryToken]
    public IActionResult Lock()
    {
        HttpContext.Session.Remove(AdminSessionKey);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MachineIssue issue, IFormFile? photo)
    {
        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Index));
        }

        if (photo is not null && photo.Length > 0)
        {
            string ext = Path.GetExtension(photo.FileName);
            if (!AllowedImageExtensions.Contains(ext) || photo.Length > 5 * 1024 * 1024)
            {
                TempData["PinError"] = "Photo must be a JPG, PNG, WebP, or GIF under 5 MB.";
                return RedirectToAction(nameof(Index));
            }

            string safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            string fullPath = Path.Combine(GetUploadsDirectory(), safeFileName);

            await using var stream = System.IO.File.Create(fullPath);
            await photo.CopyToAsync(stream);

            issue.PhotoFileName = safeFileName;
        }

        issue.MachineName = issue.MachineName.Trim();
        issue.ReportedAt = DateTime.Now;
        issue.Status = "Open";

        issue.Category = AllowedCategories.TryGetValue((issue.Category ?? string.Empty).Trim(), out var validCategory)
            ? validCategory
            : "Information";

        _db.MachineIssues.Add(issue);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        string machineName,
        string category,
        string description,
        string? reportedBy,
        string status,
        IFormFile? photo,
        bool removePhoto = false)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var issue = await _db.MachineIssues.FindAsync(id);
        if (issue is null)
        {
            return RedirectToAction(nameof(Index));
        }

        if (photo is not null && photo.Length > 0)
        {
            string ext = Path.GetExtension(photo.FileName);
            if (!AllowedImageExtensions.Contains(ext) || photo.Length > 5 * 1024 * 1024)
            {
                TempData["PinError"] = "Photo must be a JPG, PNG, WebP, or GIF under 5 MB.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(issue.PhotoFileName))
            {
                string oldPath = Path.Combine(GetUploadsDirectory(), Path.GetFileName(issue.PhotoFileName));
                if (System.IO.File.Exists(oldPath))
                {
                    System.IO.File.Delete(oldPath);
                }
            }

            string safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            string fullPath = Path.Combine(GetUploadsDirectory(), safeFileName);

            await using var stream = System.IO.File.Create(fullPath);
            await photo.CopyToAsync(stream);

            issue.PhotoFileName = safeFileName;
        }
        else if (removePhoto && !string.IsNullOrWhiteSpace(issue.PhotoFileName))
        {
            string oldPath = Path.Combine(GetUploadsDirectory(), Path.GetFileName(issue.PhotoFileName));
            if (System.IO.File.Exists(oldPath))
            {
                System.IO.File.Delete(oldPath);
            }

            issue.PhotoFileName = null;
        }

        if (!string.IsNullOrWhiteSpace(description))
        {
            issue.Description = description.Trim();
        }

        issue.Category = AllowedCategories.TryGetValue((category ?? string.Empty).Trim(), out var validCategory)
            ? validCategory
            : "Information";

        string normalizedStatus = string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase)
            ? "Resolved"
            : "Open";

        if (normalizedStatus == "Resolved" && issue.Status != "Resolved")
        {
            issue.ResolvedAt = DateTime.Now;
        }
        else if (normalizedStatus == "Open")
        {
            issue.ResolvedAt = null;
        }

        issue.Status = normalizedStatus;

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("resolve/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var issue = await _db.MachineIssues.FindAsync(id);
        if (issue is not null)
        {
            issue.Status = "Resolved";
            issue.ResolvedAt = DateTime.Now;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var issue = await _db.MachineIssues.FindAsync(id);
        if (issue is not null)
        {
            if (!string.IsNullOrWhiteSpace(issue.PhotoFileName))
            {
                string filePath = Path.Combine(GetUploadsDirectory(), Path.GetFileName(issue.PhotoFileName));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _db.MachineIssues.Remove(issue);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    //[HttpGet("backup")]
    //public async Task<IActionResult> DownloadBackup()
    //{
    //    if (!IsAdmin())
    //    {
    //        return Forbid();
    //    }

    //    string dbPath = Path.Combine(GetDataDirectory(), "pinissues.db");
    //    if (!System.IO.File.Exists(dbPath))
    //    {
    //        return NotFound();
    //    }

    //    await _db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);");

    //    byte[] bytes = await System.IO.File.ReadAllBytesAsync(dbPath);
    //    string fileName = $"pinissues-backup-{DateTime.Now:yyyyMMdd-HHmm}.db";
    //    return File(bytes, "application/x-sqlite3", fileName);
    //}

    [HttpGet("backup-zip")]
    public async Task<IActionResult> DownloadFullBackupZip()
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        string dataDir = GetDataDirectory();
        string dbPath = Path.Combine(dataDir, "pinissues.db");
        string uploadsDir = GetUploadsDirectory();

        if (!System.IO.File.Exists(dbPath))
        {
            return NotFound();
        }

        await _db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);");

        string tempZipPath = Path.Combine(Path.GetTempPath(), $"pinissues-full-{Guid.NewGuid():N}.zip");
        try
        {
            using (var archive = ZipFile.Open(tempZipPath, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(dbPath, "pinissues.db");

                if (Directory.Exists(uploadsDir))
                {
                    foreach (string file in Directory.GetFiles(uploadsDir))
                    {
                        archive.CreateEntryFromFile(file, $"uploads/{Path.GetFileName(file)}");
                    }
                }
            }

            byte[] zipBytes = await System.IO.File.ReadAllBytesAsync(tempZipPath);
            string fileName = $"pinissues-full-backup-{DateTime.Now:yyyyMMdd-HHmm}.zip";
            return File(zipBytes, "application/zip", fileName);
        }
        finally
        {
            if (System.IO.File.Exists(tempZipPath))
            {
                System.IO.File.Delete(tempZipPath);
            }
        }
    }

    [HttpPost("restore")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreBackup(IFormFile? backupFile)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        if (backupFile is null || backupFile.Length == 0)
        {
            TempData["PinError"] = "Please select a valid .db or .zip backup file.";
            return RedirectToAction(nameof(Index));
        }

        string dataDir = GetDataDirectory();
        string uploadsDir = GetUploadsDirectory();
        string dbPath = Path.Combine(dataDir, "pinissues.db");

        string tempDir = Path.Combine(Path.GetTempPath(), $"pinissues_restore_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            string ext = Path.GetExtension(backupFile.FileName).ToLowerInvariant();
            string candidateDbPath;
            string? extractedUploadsDir = null;

            if (ext == ".zip")
            {
                string tempZipPath = Path.Combine(tempDir, "upload.zip");
                await using (var zipStream = new FileStream(tempZipPath, FileMode.Create))
                {
                    await backupFile.CopyToAsync(zipStream);
                }

                string extractDir = Path.Combine(tempDir, "extracted");
                ZipFile.ExtractToDirectory(tempZipPath, extractDir);

                candidateDbPath = Path.Combine(extractDir, "pinissues.db");
                if (!System.IO.File.Exists(candidateDbPath))
                {
                    candidateDbPath = Directory.GetFiles(extractDir, "*.db", SearchOption.AllDirectories)
                        .FirstOrDefault() ?? string.Empty;
                }

                if (string.IsNullOrEmpty(candidateDbPath) || !System.IO.File.Exists(candidateDbPath))
                {
                    TempData["PinError"] = "Invalid ZIP backup: no SQLite .db file found inside the archive.";
                    return RedirectToAction(nameof(Index));
                }

                string candidateUploads = Path.Combine(extractDir, "uploads");
                if (Directory.Exists(candidateUploads))
                {
                    extractedUploadsDir = candidateUploads;
                }
            }
            else
            {
                candidateDbPath = Path.Combine(tempDir, "upload.db");
                await using var dbStream = new FileStream(candidateDbPath, FileMode.Create);
                await backupFile.CopyToAsync(dbStream);
            }

            // Verify the SQLite3 16-byte magic header
            var header = new byte[16];
            await using (var checkStream = new FileStream(candidateDbPath, FileMode.Open, FileAccess.Read))
            {
                if (await checkStream.ReadAsync(header) < 16 ||
                    Encoding.ASCII.GetString(header) != "SQLite format 3\0")
                {
                    TempData["PinError"] = "Invalid file: the uploaded file is not a valid SQLite 3 database.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Release all SQLite locks before swapping files
            await _db.DisposeAsync();
            SqliteConnection.ClearAllPools();

            if (System.IO.File.Exists(dbPath))
            {
                System.IO.File.Copy(dbPath, $"{dbPath}.pre-restore.bak", overwrite: true);
            }

            string walPath = dbPath + "-wal";
            string shmPath = dbPath + "-shm";
            if (System.IO.File.Exists(walPath)) System.IO.File.Delete(walPath);
            if (System.IO.File.Exists(shmPath)) System.IO.File.Delete(shmPath);

            System.IO.File.Copy(candidateDbPath, dbPath, overwrite: true);

            int restoredPhotosCount = 0;
            if (!string.IsNullOrEmpty(extractedUploadsDir))
            {
                foreach (string srcFile in Directory.GetFiles(extractedUploadsDir))
                {
                    string safeName = Path.GetFileName(srcFile);
                    if (!AllowedImageExtensions.Contains(Path.GetExtension(safeName)))
                    {
                        continue;
                    }

                    string destFile = Path.Combine(uploadsDir, safeName);
                    System.IO.File.Copy(srcFile, destFile, overwrite: true);
                    restoredPhotosCount++;
                }
            }

            TempData["BackupSuccess"] = extractedUploadsDir is not null
                ? $"Full backup restored successfully (database + {restoredPhotosCount} photo(s))."
                : "Database backup restored successfully.";
        }
        catch (Exception ex)
        {
            TempData["PinError"] = $"Database restore failed: {ex.Message}";
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }

        return RedirectToAction(nameof(Index));
    }
}
