using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class IfpaSystemStats
    {
        [JsonPropertyName("current_rank")]
        public string? CurrentRank { get; set; }

        [JsonPropertyName("last_month_rank")]
        public string? LastMonthRank { get; set; }

        [JsonPropertyName("highest_rank")]
        public string? HighestRank { get; set; }

        [JsonPropertyName("highest_rank_date")]
        public string? HighestRankDate { get; set; }

        [JsonPropertyName("current_points")]
        public string? CurrentPoints { get; set; }

        [JsonPropertyName("all_time_points")]
        public string? AllTimePoints { get; set; }

        [JsonPropertyName("best_finish")]
        public string? BestFinish { get; set; }

        [JsonPropertyName("average_finish")]
        public string? AverageFinish { get; set; }

        [JsonPropertyName("total_events_all_time")]
        public string? TotalEventsAllTime { get; set; }

        [JsonPropertyName("total_active_events")]
        public string? TotalActiveEvents { get; set; }

        [JsonPropertyName("top_3_last_3_years")]
        public string? Top3Last3Years { get; set; }

        [JsonPropertyName("top_10_last_3_years")]
        public string? Top10Last3Years { get; set; }

        [JsonPropertyName("ratings_rank")]
        public string? RatingsRank { get; set; }

        [JsonPropertyName("ratings_value")]
        public string? RatingsValue { get; set; }

        [JsonPropertyName("efficiency_rank")]
        public string? EfficiencyRank { get; set; }

        [JsonPropertyName("efficiency_value")]
        public string? EfficiencyValue { get; set; }
    }
}
