using Microsoft.Extensions.Caching.Memory;
using Pinissues.Models;
using System.Net.Http.Headers;
using System.Text.Json;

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


    public async Task<List<MatchplayTournamentItem>> GetUserActiveOrPlannedTournaments(
    int userId,
    CancellationToken cancellationToken = default)
    {
        string cacheKey = $"matchplay:user:active-planned:{userId}";
        if (_cache.TryGetValue(cacheKey, out List<MatchplayTournamentItem>? cached) && cached is not null)
        {
            return cached;
        }

        var startedTask = _http.GetAsync($"api/tournaments?played={userId}&status=started&limit=50", cancellationToken);
        var plannedTask = _http.GetAsync($"api/tournaments?played={userId}&status=planned&limit=50", cancellationToken);

        await Task.WhenAll(startedTask, plannedTask);

        using var startedResponse = startedTask.Result;
        using var plannedResponse = plannedTask.Result;

        var combined = new List<MatchplayTournamentItem>();

        if (startedResponse.IsSuccessStatusCode)
        {
            var started = await startedResponse.Content.ReadFromJsonAsync<MatchplayTournamentsResponse>(
                cancellationToken: cancellationToken);
            if (started?.Data is not null)
            {
                combined.AddRange(started.Data);
            }
        }

        if (plannedResponse.IsSuccessStatusCode)
        {
            var planned = await plannedResponse.Content.ReadFromJsonAsync<MatchplayTournamentsResponse>(
                cancellationToken: cancellationToken);
            if (planned?.Data is not null)
            {
                combined.AddRange(planned.Data);
            }
        }

        var distinct = combined
            .DistinctBy(t => t.TournamentId)
            .ToList();

        _cache.Set(cacheKey, distinct, TimeSpan.FromSeconds(60));
        return distinct;
    }



    public async Task<MatchplayPlayerDiscoveryResult> DiscoverMatchplayIdsFromRecentTournaments(
    IEnumerable<int> seedUserIds,
    int recentTournamentsPerUser = 15,
    CancellationToken cancellationToken = default)
    {
        var tournamentIds = new HashSet<int>();

        foreach (int userId in seedUserIds.Distinct())
        {
            var recent = await GetUserTournaments(userId, recentTournamentsPerUser, cancellationToken);
            foreach (var t in recent)
            {
                tournamentIds.Add(t.TournamentId);
            }
        }

        var byIfpaId = new Dictionary<int, (int? MatchplayUserId, string? Name)>();
        var byName = new Dictionary<string, (int? MatchplayUserId, int? IfpaId)>(StringComparer.OrdinalIgnoreCase);

        foreach (int tournamentId in tournamentIds.Take(30))
        {
            using var response = await _http.GetAsync(
                $"api/tournaments/{tournamentId}?includePlayers=true",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                continue;
            }

            using var doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);

            if (!doc.RootElement.TryGetProperty("data", out var dataEl) ||
                !dataEl.TryGetProperty("players", out var playersEl) ||
                playersEl.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var pEl in playersEl.EnumerateArray())
            {
                string? name = pEl.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String
                    ? nameEl.GetString()?.Trim()
                    : null;

                int? ifpaId = pEl.TryGetProperty("ifpaId", out var ifpaEl) && ifpaEl.ValueKind == JsonValueKind.Number && ifpaEl.TryGetInt32(out int parsedIfpa) && parsedIfpa > 0
                    ? parsedIfpa
                    : null;

                int? claimedBy = pEl.TryGetProperty("claimedBy", out var claimedEl) && claimedEl.ValueKind == JsonValueKind.Number && claimedEl.TryGetInt32(out int parsedClaimed) && parsedClaimed > 0
                    ? parsedClaimed
                    : null;

                if (ifpaId.HasValue)
                {
                    if (!byIfpaId.TryGetValue(ifpaId.Value, out var existingIfpa) ||
                        (!existingIfpa.MatchplayUserId.HasValue && claimedBy.HasValue))
                    {
                        byIfpaId[ifpaId.Value] = (claimedBy ?? existingIfpa.MatchplayUserId, name ?? existingIfpa.Name);
                    }
                }

                if (!string.IsNullOrWhiteSpace(name))
                {
                    if (!byName.TryGetValue(name, out var existingName) ||
                        (!existingName.MatchplayUserId.HasValue && claimedBy.HasValue) ||
                        (!existingName.IfpaId.HasValue && ifpaId.HasValue))
                    {
                        byName[name] = (
                            claimedBy ?? existingName.MatchplayUserId,
                            ifpaId ?? existingName.IfpaId);
                    }
                }
            }
        }

        return new MatchplayPlayerDiscoveryResult(
            TournamentsScanned: Math.Min(tournamentIds.Count, 30),
            ByIfpaId: byIfpaId,
            ByName: byName);
    }




}
public record MatchplayPlayerDiscoveryResult(
    int TournamentsScanned,
    Dictionary<int, (int? MatchplayUserId, string? Name)> ByIfpaId,
    Dictionary<string, (int? MatchplayUserId, int? IfpaId)> ByName);

