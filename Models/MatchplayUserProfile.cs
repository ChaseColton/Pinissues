using System.Text.Json.Serialization;

namespace Pinissues.Models
{

    public class MatchplayUserProfile
    {
        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("ifpaId")]
        public int? IfpaId { get; set; }

        [JsonPropertyName("rating")]
        public MatchplayRating? Rating { get; set; }
    }

}
