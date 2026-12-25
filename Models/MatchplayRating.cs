using System.Text.Json.Serialization;

namespace Pinissues.Models
{

    public class MatchplayRating
    {
        [JsonPropertyName("rating")]
        public int? Value { get; set; }

        [JsonPropertyName("rd")]
        public int? Rd { get; set; }

        [JsonPropertyName("lowerBound")]
        public int? LowerBound { get; set; }
    }
}
