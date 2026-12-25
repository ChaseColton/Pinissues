using System.Text.Json.Serialization;

namespace Pinissues.Models;

public class MatchplayUserResponse
{
    [JsonPropertyName("data")]
    public MatchplayUserProfile? Data { get; set; }
}





