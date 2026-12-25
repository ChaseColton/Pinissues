using System.Text.Json.Serialization;

namespace Pinissues.Models;

    public class IfpaPlayerCardResponse
    {
        [JsonPropertyName("series_code")]
        public string? SeriesCode { get; set; }

        [JsonPropertyName("region_code")]
        public string? RegionCode { get; set; }

        [JsonPropertyName("year")]
        public int Year { get; set; }

        [JsonPropertyName("player_id")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int PlayerId { get; set; }

        [JsonPropertyName("player_name")]
        public string? PlayerName { get; set; }

        [JsonPropertyName("player_card")]
        public List<IfpaPlayerCardEvent> PlayerCard { get; set; } = [];
    }
