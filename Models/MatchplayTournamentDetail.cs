using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class MatchplayTournamentDetail
    {
        [JsonPropertyName("tournamentId")]
        public int TournamentId { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("startUtc")]
        public string? StartUtc { get; set; }

        [JsonPropertyName("players")]
        public List<MatchplayTournamentPlayer> Players { get; set; } = [];
    }
}
