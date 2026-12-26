using System.Text.Json.Serialization;

namespace Pinissues.Models;

public class IfpaTournamentSearchResponse
{
    [JsonPropertyName("total_results")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int TotalResults { get; set; }

    [JsonPropertyName("tournaments")]
    public List<IfpaUpcomingTournament> Tournaments { get; set; } = [];
}