using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class IfpaPlayerDetailsResponse
    {
        [JsonPropertyName("player")]
        public List<IfpaPlayerProfile> Player { get; set; } = [];
    }
}
