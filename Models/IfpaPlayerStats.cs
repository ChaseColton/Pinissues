using System.Text.Json.Serialization;

namespace Pinissues.Models;

public class IfpaPlayerStats
{
    [JsonPropertyName("system")]
    public IfpaPlayerStatsSystem? System { get; set; }

    [JsonPropertyName("years_active")]
    public string? YearsActive { get; set; }
}
