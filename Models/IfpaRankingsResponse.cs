using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class IfpaRankingsResponse
    {
        [JsonPropertyName("total_count")]
        public int TotalCount { get; set; }

        [JsonPropertyName("rankings")]
        public List<IfpaPlayerRanking> Rankings { get; set; } = [];
    }
}
