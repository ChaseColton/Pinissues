using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class IfpaPlayerDetailsResponse
    {
        [JsonPropertyName("player")]
        public List<IfpaPlayerProfile> Player { get; set; } = [];

        [JsonPropertyName("age")]
        public JsonElement? Age { get; set; }

        [JsonIgnore]
        public int? ParsedAge
        {
            get
            {
                if (Age is not JsonElement el) return null;
                if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int num)) return num;
                if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out int parsed)) return parsed;
                return null;
            }
        }
    }
}
