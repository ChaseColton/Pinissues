using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class IfpaPlayerSeriesHistory
    {
        [JsonPropertyName("series_code")]
        public string? SeriesCode { get; set; }

        [JsonPropertyName("region_code")]
        public string? RegionCode { get; set; }

        [JsonPropertyName("region_name")]
        public string? RegionName { get; set; }

        [JsonPropertyName("year")]
        public string? Year { get; set; }

        [JsonPropertyName("total_points")]
        public string? TotalPoints { get; set; }

        [JsonPropertyName("series_rank")]
        public string? SeriesRank { get; set; }

        [JsonPropertyName("system")]
        public string? System { get; set; }
    }
}
