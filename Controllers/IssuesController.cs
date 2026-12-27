using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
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

    private static string GetUploadsDirectory()
    {
        string? azureHome = Environment.GetEnvironmentVariable("HOME");
        string baseDir = !string.IsNullOrWhiteSpace(azureHome)
            ? Path.Combine(azureHome, "data")
            : Path.Combine(Directory.GetCurrentDirectory(), "App_Data");

        string uploadsDir = Path.Combine(baseDir, "uploads");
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

        //if (!string.IsNullOrWhiteSpace(machineName))
        //{
        //    issue.MachineName = machineName.Trim();
        //}

        if (!string.IsNullOrWhiteSpace(description))
        {
            issue.Description = description.Trim();
        }

        //issue.ReportedBy = string.IsNullOrWhiteSpace(reportedBy) ? null : reportedBy.Trim();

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



    [HttpGet("backup")]
    public IActionResult DownloadBackup()
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        string? azureHome = Environment.GetEnvironmentVariable("HOME");
        string dataDir = !string.IsNullOrWhiteSpace(azureHome)
            ? Path.Combine(azureHome, "data")
            : Path.Combine(Directory.GetCurrentDirectory(), "App_Data");

        string dbPath = Path.Combine(dataDir, "pinissues.db");
        if (!System.IO.File.Exists(dbPath))
        {
            return NotFound();
        }

        // Copy to a temp stream so SQLite isn't locked during download
        byte[] bytes = System.IO.File.ReadAllBytes(dbPath);
        string fileName = $"pinissues-backup-{DateTime.Now:yyyyMMdd-HHmm}.db";
        return File(bytes, "application/x-sqlite3", fileName);
    }

}
