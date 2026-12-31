using System.ComponentModel.DataAnnotations;

namespace Pinissues.Models;

public class TimeOutPlayer
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int? IfpaId { get; set; }

    public int? MatchplayUserId { get; set; }
}
