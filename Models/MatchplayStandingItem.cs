using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class MatchplayStandingItem
    {
        [JsonPropertyName("position")]
        public int Position { get; set; }

        [JsonPropertyName("playerId")]
        public int PlayerId { get; set; }

        [JsonPropertyName("points")]
        public decimal? Points { get; set; }

        [JsonPropertyName("gamesPlayed")]
        public int? GamesPlayed { get; set; }

        [JsonPropertyName("tiebreaker")]
        public string? Tiebreaker { get; set; }
    }
}
