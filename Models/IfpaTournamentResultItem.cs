using System.Text.Json.Serialization;

namespace Pinissues.Models;

public class IfpaTournamentResultItem
{
    // Kept as string? because suppressed players have "player_id": ""
    [JsonPropertyName("player_id")]
    public string? PlayerId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("profile_photo")]
    public string? ProfilePhoto { get; set; }

    [JsonPropertyName("country_name")]
    public string? CountryName { get; set; }

    [JsonPropertyName("country_code")]
    public string? CountryCode { get; set; }

    [JsonPropertyName("position")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Position { get; set; }

    [JsonPropertyName("points")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal Points { get; set; }

    [JsonPropertyName("wppr_rank")]
    public string? WpprRank { get; set; }

    // Can be a numeric string ("1312.34") or "Not Rated"
    [JsonPropertyName("ratings_value")]
    public string? RatingsValue { get; set; }

    [JsonPropertyName("excluded_flag")]
    public string? ExcludedFlag { get; set; }

    // Helper property for clean integer checks in Razor views
    [JsonIgnore]
    public int? ParsedPlayerId => int.TryParse(PlayerId, out var id) ? id : null;
}