using System.Text.Json.Serialization;

namespace Pinissues.Models
{
    public class IfpaPlayerStatsSystem
    {
        [JsonPropertyName("open")]
        public IfpaSystemStats? Open { get; set; }
    }
}
