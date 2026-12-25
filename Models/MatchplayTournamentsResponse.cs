using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class MatchplayTournamentsResponse
    {
        [JsonPropertyName("data")]
        public List<MatchplayTournamentItem> Data { get; set; } = [];
    }
}
