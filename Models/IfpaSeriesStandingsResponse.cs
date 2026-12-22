namespace Pinissues.Models
{
    using System.Text.Json.Serialization;

    public class IfpaSeriesStandingsResponse
    {
        [JsonPropertyName("series_code")]
        public string SeriesCode { get; set; } = string.Empty;

        [JsonPropertyName("region_code")]
        public string RegionCode { get; set; } = string.Empty;

        [JsonPropertyName("region_name")]
        public string RegionName { get; set; } = string.Empty;

        [JsonPropertyName("prize_fund")]
        public decimal PrizeFund { get; set; }

        [JsonPropertyName("year")]
        public int Year { get; set; }

        [JsonPropertyName("standings")]
        public List<IfpaSeriesStandingRow> Standings { get; set; } = new();
    }

    public class IfpaSeriesStandingRow
    {
        [JsonPropertyName("series_rank")]
        public int SeriesRank { get; set; }

        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }

        [JsonPropertyName("player_name")]
        public string PlayerName { get; set; } = string.Empty;

        [JsonPropertyName("city")]
        public string City { get; set; } = string.Empty;

        [JsonPropertyName("stateprov_code")]
        public string StateProvCode { get; set; } = string.Empty;

        [JsonPropertyName("country_code")]
        public string CountryCode { get; set; } = string.Empty;

        [JsonPropertyName("country_name")]
        public string CountryName { get; set; } = string.Empty;

        [JsonPropertyName("wppr_points")]
        public decimal WpprPoints { get; set; }

        [JsonPropertyName("event_count")]
        public int EventCount { get; set; }

        [JsonPropertyName("win_count")]
        public int WinCount { get; set; }
    }
}
