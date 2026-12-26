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

    public IssuesController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private bool IsAdmin() => HttpContext.Session.GetString(AdminSessionKey) == "true";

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
            .OrderByDescending(i => i.ReportedAt)
            .ToListAsync();

        return View(issues);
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
    public async Task<IActionResult> Create(MachineIssue issue)
    {
        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Index));
        }

        issue.MachineName = issue.MachineName.Trim();
        issue.ReportedAt = DateTime.Now;
        issue.Status = "Open";
        _db.MachineIssues.Add(issue);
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
            _db.MachineIssues.Remove(issue);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
