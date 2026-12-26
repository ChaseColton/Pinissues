using System.ComponentModel.DataAnnotations;

namespace Pinissues.Models;

public class MachineIssue
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Machine")]
    [StringLength(100)]
    public string MachineName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Issue Description")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Reported By")]
    [StringLength(100)]
    public string? ReportedBy { get; set; }

    [Required]
    public string Status { get; set; } = "Open"; // Open, In Progress, Resolved

    public DateTime ReportedAt { get; set; } = DateTime.Now;
    public DateTime? ResolvedAt { get; set; }
}
