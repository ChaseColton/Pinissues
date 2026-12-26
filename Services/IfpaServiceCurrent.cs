using Microsoft.Extensions.Caching.Memory;
using Pinissues.Models;

namespace Pinissues.Services;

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

    public Task<IfpaSeriesStandingsResponse> GetRegionRankings(
        string regionCode = "IA",
        int? year = null,
        CancellationToken cancellationToken = default)
    {
        int targetYear = year ?? DateTime.UtcNow.Year;
        string normalizedRegion = string.IsNullOrWhiteSpace(regionCode)
            ? "IA"
            : regionCode.Trim().ToUpperInvariant();

        string cacheKey = $"ifpa:nacs:standings:{targetYear}:{normalizedRegion}";
        string safePath = $"series/NACS/standings?year={targetYear}&region_code={Uri.EscapeDataString(normalizedRegion)}";

        return GetFromIfpaAsync<IfpaSeriesStandingsResponse>(
            cacheKey,
            safePath,
            TimeSpan.FromMinutes(30),
            cancellationToken);
    }

    public Task<IfpaTournamentResultsResponse> GetTournamentResults(
        int tournamentId,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"ifpa:tournament:results:{tournamentId}";
        string safePath = $"tournament/{tournamentId}/results";

        return GetFromIfpaAsync<IfpaTournamentResultsResponse>(
            cacheKey,
            safePath,
            TimeSpan.FromMinutes(60),
            cancellationToken);
    }

    public Task<IfpaPlayerDetailsResponse> GetPlayerDetails(
        int playerId,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"ifpa:player:details:{playerId}";
        string safePath = $"player/{playerId}";

        return GetFromIfpaAsync<IfpaPlayerDetailsResponse>(
            cacheKey,
            safePath,
            TimeSpan.FromMinutes(30),
            cancellationToken);
    }

    private async Task<T> GetFromIfpaAsync<T>(
        string cacheKey,
        string safePath,
        TimeSpan cacheDuration,
        CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(cacheKey, out T? cached) && cached is not null)
        {
            return cached;
        }

        string apiKey = _config["Ifpa:ApiKey"]
            ?? throw new InvalidOperationException("IFPA API key is missing from configuration.");

        string separator = safePath.Contains('?') ? "&" : "?";
        string requestUrl = $"{safePath}{separator}api_key={Uri.EscapeDataString(apiKey)}";

        using var response = await _http.GetAsync(requestUrl, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"IFPA API request to '{safePath}' failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).",
                null,
                response.StatusCode);
        }

        var data = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException($"Failed to deserialize IFPA response for '{safePath}'.");

        _cache.Set(cacheKey, data, cacheDuration);
        return data;
    }




    public Task<IfpaTournamentSearchResponse> GetUpcomingTournaments(
    double latitude = 42.03471,
    double longitude = -93.61994,
    int radiusMiles = 60,
    int daysAhead = 31,
    CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var endDate = today.AddDays(daysAhead);

        string startStr = today.ToString("yyyy-MM-dd");
        string endStr = endDate.ToString("yyyy-MM-dd");

        string cacheKey = $"ifpa:tournaments:upcoming:{startStr}:{endStr}:{latitude}:{longitude}:{radiusMiles}";
        string safePath = $"tournament/search?start_date={startStr}&end_date={endStr}&total=50&latitude={latitude}&longitude={longitude}&radius={radiusMiles}&distance_unit=m&sort_mode=START_DATE";

        return GetFromIfpaAsync<IfpaTournamentSearchResponse>(
            cacheKey,
            safePath,
            TimeSpan.FromMinutes(30),
            cancellationToken);
    }




}
