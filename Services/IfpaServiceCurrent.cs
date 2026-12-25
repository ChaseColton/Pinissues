using Microsoft.Extensions.Caching.Memory;
using Pinissues.Models;

public class IfpaServiceCurrent
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;

    public IfpaServiceCurrent(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http;
        _config = config;
        _cache = cache;
        _http.BaseAddress = new Uri("https://api.ifpapinball.com/");
    }

    public async Task<IfpaSeriesStandingsResponse> GetRegionRankings(
        string regionCode = "IA",
        int? year = null,
        CancellationToken cancellationToken = default)
    {
        // 1. Parameterize state/region and year with defaults
        int targetYear = year ?? DateTime.UtcNow.Year;
        string normalizedRegion = string.IsNullOrWhiteSpace(regionCode)
            ? "IA"
            : regionCode.Trim().ToUpperInvariant();

        // 2. Check IMemoryCache before hitting the IFPA API
        string cacheKey = $"ifpa:nacs:standings:{targetYear}:{normalizedRegion}";
        if (_cache.TryGetValue(cacheKey, out IfpaSeriesStandingsResponse? cached) && cached is not null)
        {
            return cached;
        }

        string apiKey = _config["Ifpa:ApiKey"]
            ?? throw new InvalidOperationException("IFPA API key is missing from configuration.");

        // 3. Keep api_key out of the URL used in error messages
        var safePath = $"series/NACS/standings?year={targetYear}&region_code={Uri.EscapeDataString(normalizedRegion)}";
        var relativeUrl = $"{safePath}&api_key={Uri.EscapeDataString(apiKey)}";

        using var response = await _http.GetAsync(relativeUrl, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"IFPA API request to '{safePath}' failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).",
                null,
                response.StatusCode);
        }

        var standings = await response.Content.ReadFromJsonAsync<IfpaSeriesStandingsResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Failed to deserialize IFPA standings response.");

        // Cache results for 30 minutes
        _cache.Set(cacheKey, standings, TimeSpan.FromMinutes(30));

        return standings;
    }




    public async Task<IfpaTournamentResultsResponse> GetTournamentResults(
    int tournamentId,
    CancellationToken cancellationToken = default)
    {
        string cacheKey = $"ifpa:tournament:results:{tournamentId}";
        if (_cache.TryGetValue(cacheKey, out IfpaTournamentResultsResponse? cached) && cached is not null)
        {
            return cached;
        }

        string apiKey = _config["Ifpa:ApiKey"]
            ?? throw new InvalidOperationException("IFPA API key is missing from configuration.");

        var safePath = $"tournament/{tournamentId}/results";
        var relativeUrl = $"{safePath}?api_key={Uri.EscapeDataString(apiKey)}";

        using var response = await _http.GetAsync(relativeUrl, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"IFPA API request to '{safePath}' failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).",
                null,
                response.StatusCode);
        }

        var results = await response.Content.ReadFromJsonAsync<IfpaTournamentResultsResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Failed to deserialize IFPA tournament results response.");

        // Completed tournament results rarely change; cache for 60 minutes
        _cache.Set(cacheKey, results, TimeSpan.FromMinutes(60));

        return results;
    }




    public async Task<IfpaPlayerDetailsResponse> GetPlayerDetails(
    int playerId,
    CancellationToken cancellationToken = default)
    {
        string cacheKey = $"ifpa:player:details:{playerId}";
        if (_cache.TryGetValue(cacheKey, out IfpaPlayerDetailsResponse? cached) && cached is not null)
        {
            return cached;
        }

        string apiKey = _config["Ifpa:ApiKey"]
            ?? throw new InvalidOperationException("IFPA API key is missing from configuration.");

        var safePath = $"player/{playerId}";
        var relativeUrl = $"{safePath}?api_key={Uri.EscapeDataString(apiKey)}";

        using var response = await _http.GetAsync(relativeUrl, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"IFPA API request to '{safePath}' failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).",
                null,
                response.StatusCode);
        }

        var details = await response.Content.ReadFromJsonAsync<IfpaPlayerDetailsResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Failed to deserialize IFPA player details response.");

        _cache.Set(cacheKey, details, TimeSpan.FromMinutes(30));

        return details;
    }





}