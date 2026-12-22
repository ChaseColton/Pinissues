namespace Pinissues.Models
{
    using System.Text.Json.Serialization;
    public class IfpaSeriesPlayerStanding
    {
        [JsonPropertyName("player_id")]
        public string PlayerId { get; set; }

        [JsonPropertyName("first_name")]
        public string FirstName { get; set; }

        [JsonPropertyName("last_name")]
        public string LastName { get; set; }

        [JsonPropertyName("series_rank")]
        public string SeriesRank { get; set; }

        [JsonPropertyName("wppr_points")]
        public string WpprPoints { get; set; }
    }

}
