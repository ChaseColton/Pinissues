using System.Text.Json.Serialization;

namespace Pinissues.Models
{   
    public class IfpaPlayerRanking
    {
        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }

        [JsonPropertyName("first_name")]
        public string FirstName { get; set; } = "";

        [JsonPropertyName("last_name")]
        public string LastName { get; set; } = "";

        [JsonPropertyName("country_name")]
        public string Country { get; set; } = "";
        
        [JsonPropertyName("current_wppr_rank")]
        public int Rank { get; set; }

        [JsonPropertyName("wppr_points")]
        public decimal WpprPoints { get; set; }
    }
}
