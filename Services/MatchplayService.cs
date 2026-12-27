using System.Net.Http.Headers;
using Microsoft.Extensions.Caching.Memory;
using Pinissues.Models;

namespace Pinissues.Services;

public class MatchplayService
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;

    public MatchplayService(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http;
        _cache = cache;
        _http.BaseAddress = new Uri("https://api.matchplay.events/");

        string token = config["Matchplay:ApiToken"]
            ?? throw new InvalidOperationException("Match Play API token is missing from configuration.");

        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<MatchplayUserProfile?> GetUserProfile(
        int userId,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"matchplay:user:{userId}";
        if (_cache.TryGetValue(cacheKey, out MatchplayUserProfile? cached))
        {
            return cached;
        }

        using var response = await _http.GetAsync($"api/users/{userId}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var result = await response.Content.ReadFromJsonAsync<MatchplayUserResponse>(cancellationToken: cancellationToken);
        if (result?.Data is not null)
        {
            _cache.Set(cacheKey, result.Data, TimeSpan.FromMinutes(30));
        }

        return result?.Data;
    }

    public async Task<List<MatchplayTournamentItem>> GetUserTournaments(
        int userId,
        int maxEvents = 500,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"matchplay:user:tournaments:{userId}:{maxEvents}";
        if (_cache.TryGetValue(cacheKey, out List<MatchplayTournamentItem>? cached) && cached is not null)
        {
            return cached;
        }

        const int pageSize = 50; // Match Play API max per page
        var allTournaments = new List<MatchplayTournamentItem>();
        int page = 1;

        while (allTournaments.Count < maxEvents)
        {
            using var response = await _http.GetAsync(
                $"api/tournaments?played={userId}&limit={pageSize}&page={page}",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                break;
            }

            var result = await response.Content.ReadFromJsonAsync<MatchplayTournamentsResponse>(
                cancellationToken: cancellationToken);

            var batch = result?.Data ?? [];
            if (batch.Count == 0)
            {
                break;
            }

            allTournaments.AddRange(batch);

            // Stop when Match Play returns a partial final page
            if (batch.Count < pageSize)
            {
                break;
            }

            page++;
        }

        var trimmed = allTournaments
            .DistinctBy(t => t.TournamentId)
            .Take(maxEvents)
            .ToList();

        _cache.Set(cacheKey, trimmed, TimeSpan.FromMinutes(15));
        return trimmed;
    }




    public async Task<MatchplayTournamentResultsViewModel?> GetTournamentResults(
    int tournamentId,
    CancellationToken cancellationToken = default)
    {
        string cacheKey = $"matchplay:tournament:results:{tournamentId}";
        if (_cache.TryGetValue(cacheKey, out MatchplayTournamentResultsViewModel? cached) && cached is not null)
        {
            return cached;
        }

        var detailTask = _http.GetAsync($"api/tournaments/{tournamentId}?includePlayers=true", cancellationToken);
        var standingsTask = _http.GetAsync($"api/tournaments/{tournamentId}/standings", cancellationToken);

        await Task.WhenAll(detailTask, standingsTask);

        using var detailResponse = detailTask.Result;
        using var standingsResponse = standingsTask.Result;

        if (!detailResponse.IsSuccessStatusCode)
        {
            return null;
        }

        var detailWrapper = await detailResponse.Content.ReadFromJsonAsync<MatchplayTournamentDetailResponse>(cancellationToken: cancellationToken);
        var detail = detailWrapper?.Data;
        if (detail is null)
        {
            return null;
        }

        List<MatchplayStandingItem> rawStandings = [];
        if (standingsResponse.IsSuccessStatusCode)
        {
            rawStandings = await standingsResponse.Content.ReadFromJsonAsync<List<MatchplayStandingItem>>(cancellationToken: cancellationToken) ?? [];
        }

        var playerLookup = detail.Players.ToDictionary(p => p.PlayerId);

        var rows = rawStandings
            .OrderBy(s => s.Position)
            .Select(s =>
            {
                playerLookup.TryGetValue(s.PlayerId, out var player);
                return new MatchplayStandingRow
                {
                    Position = s.Position,
                    PlayerId = s.PlayerId,
                    PlayerName = player?.Name ?? $"Player #{s.PlayerId}",
                    IfpaId = player?.IfpaId,
                    Points = s.Points,
                    GamesPlayed = s.GamesPlayed
                };
            })
            .ToList();

        var viewModel = new MatchplayTournamentResultsViewModel
        {
            TournamentId = detail.TournamentId,
            Name = detail.Name,
            Status = detail.Status,
            Type = detail.Type,
            StartUtc = detail.StartUtc,
            Standings = rows
        };

        // Cache completed tournaments for 60 minutes; active tournaments for 30 seconds
        var cacheDuration = string.Equals(detail.Status, "completed", StringComparison.OrdinalIgnoreCase)
            ? TimeSpan.FromMinutes(60)
            : TimeSpan.FromSeconds(30);

        _cache.Set(cacheKey, viewModel, cacheDuration);
        return viewModel;
    }



}
