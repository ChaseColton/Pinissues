using System.Text.Json.Serialization;

namespace Pinissues.Models;

public class IfpaUpcomingTournament
{
    [JsonPropertyName("tournament_id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int TournamentId { get; set; }

    [JsonPropertyName("tournament_name")]
    public string? TournamentName { get; set; }

    [JsonPropertyName("event_name")]
    public string? EventName { get; set; }

    [JsonPropertyName("event_start_date")]
    public string? EventStartDate { get; set; }

    [JsonPropertyName("event_end_date")]
    public string? EventEndDate { get; set; }

    [JsonPropertyName("address1")]
    public string? Address1 { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("stateprov")]
    public string? StateProv { get; set; }

    [JsonPropertyName("qualifying_format")]
    public string? QualifyingFormat { get; set; }

    [JsonPropertyName("finals_format")]
    public string? FinalsFormat { get; set; }

    [JsonPropertyName("director_name")]
    public string? DirectorName { get; set; }

    [JsonPropertyName("website")]
    public string? Website { get; set; }

    [JsonPropertyName("details")]
    public string? Details { get; set; }
}
