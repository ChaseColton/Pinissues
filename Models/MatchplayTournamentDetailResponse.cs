using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class MatchplayTournamentDetailResponse
    {
        [JsonPropertyName("data")]
        public MatchplayTournamentDetail? Data { get; set; }
    }
}
