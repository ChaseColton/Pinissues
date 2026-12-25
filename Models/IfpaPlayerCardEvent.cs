using System.Text.Json.Serialization;

namespace Pinissues.Models;

public class IfpaPlayerCardEvent
{
    [JsonPropertyName("tournament_id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int TournamentId { get; set; }

    [JsonPropertyName("tournament_name")]
    public string? TournamentName { get; set; }

    [JsonPropertyName("event_name")]
    public string? EventName { get; set; }

    [JsonPropertyName("event_end_date")]
    public string? EventEndDate { get; set; }

    [JsonPropertyName("wppr_points")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal WpprPoints { get; set; }

    [JsonPropertyName("region_event_rank")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int RegionEventRank { get; set; }
}