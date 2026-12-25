using Microsoft.Extensions.Caching.Memory;
using Pinissues.Models;

namespace Pinissues.Services;

public class IfpaPlayerCardService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;

    public IfpaPlayerCardService(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http;
        _config = config;
        _cache = cache;
        _http.BaseAddress = new Uri("https://api.ifpapinball.com/");
    }

    public async Task<IfpaPlayerCardResponse> GetPlayerCard(
        int playerId,
        string regionCode = "IA",
        int? year = null,
        CancellationToken cancellationToken = default)
    {
        int targetYear = year ?? DateTime.UtcNow.Year;
        string normalizedRegion = string.IsNullOrWhiteSpace(regionCode)
            ? "IA"
            : regionCode.Trim().ToUpperInvariant();

        string cacheKey = $"ifpa:nacs:playercard:{targetYear}:{normalizedRegion}:{playerId}";
        if (_cache.TryGetValue(cacheKey, out IfpaPlayerCardResponse? cached) && cached is not null)
        {
            return cached;
        }

        string apiKey = _config["Ifpa:ApiKey"]
            ?? throw new InvalidOperationException("IFPA API key is missing from configuration.");

        var safePath = $"series/NACS/player_card/{playerId}?year={targetYear}&region_code={Uri.EscapeDataString(normalizedRegion)}";
        var relativeUrl = $"{safePath}&api_key={Uri.EscapeDataString(apiKey)}";

        using var response = await _http.GetAsync(relativeUrl, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"IFPA API request to '{safePath}' failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).",
                null,
                response.StatusCode);
        }

        var card = await response.Content.ReadFromJsonAsync<IfpaPlayerCardResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Failed to deserialize IFPA player card response.");

        _cache.Set(cacheKey, card, TimeSpan.FromMinutes(30));

        return card;
    }
}