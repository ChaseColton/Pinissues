using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class MatchplayTournamentPlayer
    {
        [JsonPropertyName("playerId")]
        public int PlayerId { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("ifpaId")]
        public int? IfpaId { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }
    }
}
