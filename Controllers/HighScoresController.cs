using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pinissues.Data;
using Pinissues.Models;

namespace Pinissues.Controllers;

[Route("high-scores")]
public class HighScoresController : Controller
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private const string AdminSessionKey = "IssuesAdminUnlocked";

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    public HighScoresController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private bool IsAdmin() => HttpContext.Session.GetString(AdminSessionKey) == "true";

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

        TempData["ScoreError"] = "Invalid Admin PIN.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("lock")]
    [ValidateAntiForgeryToken]
    public IActionResult Lock()
    {
        HttpContext.Session.Remove(AdminSessionKey);
        return RedirectToAction(nameof(Index));
    }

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
    public async Task<IActionResult> Index(string? machine = null)
    {
        ViewBag.Machines = await _db.Machines
            .OrderBy(m => m.Name)
            .ToListAsync();

        // Only machines that actually have at least one high score posted
        ViewBag.ScoredMachines = await _db.HighScores
            .Select(s => s.MachineName)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync();

        ViewBag.SelectedMachine = machine;
        ViewBag.IsAdmin = IsAdmin();

        var query = _db.HighScores.AsQueryable();

        if (!string.IsNullOrWhiteSpace(machine))
        {
            query = query.Where(s => s.MachineName == machine);
        }

        var scores = await query
            .OrderByDescending(s => s.Score)
            .ToListAsync();

        return View(scores);
    }


    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string machineName,
        string playerName,
        string score,
        DateOnly dateAchieved,
        IFormFile? photo)
    {
        string cleanScore = (score ?? string.Empty).Replace(",", "").Trim();

        if (string.IsNullOrWhiteSpace(machineName) ||
            string.IsNullOrWhiteSpace(playerName) ||
            !long.TryParse(cleanScore, out long parsedScore) ||
            parsedScore <= 0)
        {
            TempData["ScoreError"] = "Please select a machine, enter your name, and provide a valid score greater than 0.";
            return RedirectToAction(nameof(Index));
        }

        string? savedPhotoFileName = null;

        if (photo is not null && photo.Length > 0)
        {
            string ext = Path.GetExtension(photo.FileName);
            if (!AllowedImageExtensions.Contains(ext) || photo.Length > 5 * 1024 * 1024)
            {
                TempData["ScoreError"] = "Photo must be a JPG, PNG, WebP, or GIF under 5 MB.";
                return RedirectToAction(nameof(Index));
            }

            string safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            string fullPath = Path.Combine(GetUploadsDirectory(), safeFileName);

            await using var stream = System.IO.File.Create(fullPath);
            await photo.CopyToAsync(stream);

            savedPhotoFileName = safeFileName;
        }

        var entry = new HighScore
        {
            MachineName = machineName.Trim(),
            PlayerName = playerName.Trim().ToUpperInvariant(),
            Score = parsedScore,
            DateAchieved = dateAchieved == default ? DateOnly.FromDateTime(DateTime.Now) : dateAchieved,
            PhotoFileName = savedPhotoFileName,
            CreatedAt = DateTime.Now
        };


        _db.HighScores.Add(entry);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }


    [HttpPost("edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
    int id,
    string machineName,
    string playerName,
    string scoreText,
    DateOnly dateAchieved,
    IFormFile? photo,
    bool removePhoto = false)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var entry = await _db.HighScores.FindAsync(id);
        if (entry is null)
        {
            return RedirectToAction(nameof(Index));
        }

        string cleanDigits = new string((scoreText ?? string.Empty).Where(char.IsDigit).ToArray());

        if (string.IsNullOrWhiteSpace(machineName) ||
            string.IsNullOrWhiteSpace(playerName) ||
            !long.TryParse(cleanDigits, out long parsedScore) ||
            parsedScore <= 0)
        {
            TempData["ScoreError"] = "Please provide a valid machine, player name, and point total.";
            return RedirectToAction(nameof(Index));
        }

        if (photo is not null && photo.Length > 0)
        {
            string ext = Path.GetExtension(photo.FileName);
            if (!AllowedImageExtensions.Contains(ext) || photo.Length > 5 * 1024 * 1024)
            {
                TempData["ScoreError"] = "Photo must be a JPG, PNG, WebP, or GIF under 5 MB.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(entry.PhotoFileName))
            {
                string oldPath = Path.Combine(GetUploadsDirectory(), Path.GetFileName(entry.PhotoFileName));
                if (System.IO.File.Exists(oldPath))
                {
                    System.IO.File.Delete(oldPath);
                }
            }

            string safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            string fullPath = Path.Combine(GetUploadsDirectory(), safeFileName);

            await using var stream = System.IO.File.Create(fullPath);
            await photo.CopyToAsync(stream);

            entry.PhotoFileName = safeFileName;
        }
        else if (removePhoto && !string.IsNullOrWhiteSpace(entry.PhotoFileName))
        {
            string oldPath = Path.Combine(GetUploadsDirectory(), Path.GetFileName(entry.PhotoFileName));
            if (System.IO.File.Exists(oldPath))
            {
                System.IO.File.Delete(oldPath);
            }

            entry.PhotoFileName = null;
        }

        entry.MachineName = machineName.Trim();
        entry.PlayerName = playerName.Trim().ToUpperInvariant();
        entry.Score = parsedScore;
        if (dateAchieved != default)
        {
            entry.DateAchieved = dateAchieved;
        }

        await _db.SaveChangesAsync();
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

        var entry = await _db.HighScores.FindAsync(id);
        if (entry is not null)
        {
            if (!string.IsNullOrWhiteSpace(entry.PhotoFileName))
            {
                string filePath = Path.Combine(GetUploadsDirectory(), Path.GetFileName(entry.PhotoFileName));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _db.HighScores.Remove(entry);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
