using System.ComponentModel.DataAnnotations;

namespace Pinissues.Models;

public class HighScore
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string MachineName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string PlayerName { get; set; } = string.Empty;

    [Range(1, long.MaxValue, ErrorMessage = "Score must be greater than 0.")]
    public long Score { get; set; }

    public DateOnly DateAchieved { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    [StringLength(255)]
    public string? PhotoFileName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
