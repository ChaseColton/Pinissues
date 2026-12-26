using System.ComponentModel.DataAnnotations;

namespace Pinissues.Models;

public class PinballMachine
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
}
