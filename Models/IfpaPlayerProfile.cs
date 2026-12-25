using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pinissues.Models;


public class IfpaPlayerProfile
{
    [JsonPropertyName("player_id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int PlayerId { get; set; }

    [JsonPropertyName("first_name")]
    public string? FirstName { get; set; }

    [JsonPropertyName("last_name")]
    public string? LastName { get; set; }

    [JsonPropertyName("initials")]
    public string? Initials { get; set; }

    [JsonPropertyName("age")]
    public JsonElement? Age { get; set; }

    [JsonIgnore]
    public int? ParsedAge
    {
        get
        {
            if (Age is not JsonElement el) return null;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int num)) return num;
            if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out int parsed)) return parsed;
            return null;
        }
    }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("stateprov")]
    public string? StateProv { get; set; }

    [JsonPropertyName("country_name")]
    public string? CountryName { get; set; }

    [JsonPropertyName("profile_photo")]
    public string? ProfilePhoto { get; set; }

    [JsonPropertyName("matchplay_events")]
    public IfpaMatchplayInfo? MatchplayEvents { get; set; }

    [JsonPropertyName("player_stats")]
    public IfpaPlayerStats? PlayerStats { get; set; }

    [JsonPropertyName("series")]
    public List<IfpaPlayerSeriesHistory> Series { get; set; } = [];
}
