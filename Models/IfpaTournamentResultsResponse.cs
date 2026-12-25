using System.Text.Json.Serialization;

namespace Pinissues.Models;

public class IfpaTournamentResultsResponse
{
    [JsonPropertyName("tournament_id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int TournamentId { get; set; }

    [JsonPropertyName("ranking_system")]
    public string? RankingSystem { get; set; }

    [JsonPropertyName("results")]
    public List<IfpaTournamentResultItem> Results { get; set; } = [];
}

