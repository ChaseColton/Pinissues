using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class IfpaMatchplayInfo
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("rating")]
        public string? Rating { get; set; }
    }
}
