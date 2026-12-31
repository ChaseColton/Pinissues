using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pinissues.Data;
using Pinissues.Models;
using Pinissues.Services;

namespace Pinissues.Controllers
{
    [Route("api/ifpa")]
    public class IfpaController : Controller
    {
        private readonly IfpaService _ifpa;
        private readonly IfpaService _ifpaCurrent;
        private readonly IfpaPlayerCardService _ifpaPlayerCard;
        private readonly MatchplayService _matchplay;
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        private const string AdminSessionKey = "IssuesAdminUnlocked";
        private const int DefaultSeedMatchplayUserId = 35055; // Chase Colton

        public IfpaController(
            IfpaService ifpa,
            IfpaService ifpaCurrent,
            IfpaPlayerCardService ifpaPlayerCard,
            MatchplayService matchplay,
            AppDbContext db,
            IConfiguration config)
        {
            _ifpa = ifpa;
            _ifpaCurrent = ifpaCurrent;
            _ifpaPlayerCard = ifpaPlayerCard;
            _matchplay = matchplay;
            _db = db;
            _config = config;
        }

        private bool IsAdmin() => HttpContext.Session.GetString(AdminSessionKey) == "true";

        // 1. Serves the HTML page (e.g., /api/ifpa/region-rankings)
        [HttpGet("region-rankings")]
        public async Task<IActionResult> RegionRankings()
        {
            ViewBag.IsAdmin = IsAdmin();
            ViewBag.TimeOutPlayers = await _db.TimeOutPlayers
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View("RegionRankings");
        }

        // Optional JSON feed for highlighting/filtering Time Out players in the DataTable
        [HttpGet("timeout-players-data")]
        public async Task<IActionResult> GetTimeOutPlayersData()
        {
            var players = await _db.TimeOutPlayers
                .OrderBy(p => p.Name)
                .Select(p => new { p.Id, p.Name, p.IfpaId, p.MatchplayUserId })
                .ToListAsync();

            return Ok(players);
        }

        [HttpPost("unlock")]
        [ValidateAntiForgeryToken]
        public IActionResult Unlock(string pin)
        {
            string expectedPin = _config["Issues:AdminPin"] ?? string.Empty;

            if (!string.IsNullOrEmpty(expectedPin) && !string.IsNullOrEmpty(pin))
            {
                byte[] expectedBytes = Encoding.UTF8.GetBytes(expectedPin);
                byte[] actualBytes = Encoding.UTF8.GetBytes(pin.Trim());

                if (expectedBytes.Length == actualBytes.Length &&
                    CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
                {
                    HttpContext.Session.SetString(AdminSessionKey, "true");
                    return RedirectToAction(nameof(RegionRankings));
                }
            }

            TempData["PinError"] = "Invalid Admin PIN.";
            return RedirectToAction(nameof(RegionRankings));
        }

        [HttpPost("lock")]
        [ValidateAntiForgeryToken]
        public IActionResult Lock()
        {
            HttpContext.Session.Remove(AdminSessionKey);
            return RedirectToAction(nameof(RegionRankings));
        }

        [HttpPost("players/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPlayer(string name, int? ifpaId, int? matchplayUserId)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            string trimmed = (name ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(trimmed))
            {
                var existing = await _db.TimeOutPlayers
                    .FirstOrDefaultAsync(p => p.Name.ToLower() == trimmed.ToLower());

                if (existing is not null)
                {
                    if (ifpaId.HasValue) existing.IfpaId = ifpaId;
                    if (matchplayUserId.HasValue) existing.MatchplayUserId = matchplayUserId;
                }
                else
                {
                    _db.TimeOutPlayers.Add(new TimeOutPlayer
                    {
                        Name = trimmed,
                        IfpaId = ifpaId,
                        MatchplayUserId = matchplayUserId
                    });
                }

                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(RegionRankings));
        }

        [HttpPost("players/delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePlayer(int id)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            var player = await _db.TimeOutPlayers.FindAsync(id);
            if (player is not null)
            {
                _db.TimeOutPlayers.Remove(player);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(RegionRankings));
        }

        [HttpPost("players/sync-matchplay")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SyncMatchplayIds(CancellationToken cancellationToken = default)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            var players = await _db.TimeOutPlayers.ToListAsync(cancellationToken);
            if (players.Count == 0)
            {
                TempData["PinError"] = "No Time Out players found to sync.";
                return RedirectToAction(nameof(RegionRankings));
            }

            var seedUserIds = players
                .Where(p => p.MatchplayUserId.HasValue && p.MatchplayUserId.Value > 0)
                .Select(p => p.MatchplayUserId!.Value)
                .Distinct()
                .ToList();

            if (seedUserIds.Count == 0)
            {
                seedUserIds.Add(DefaultSeedMatchplayUserId);
            }

            var discovery = await _matchplay.DiscoverMatchplayIdsFromRecentTournaments(
                seedUserIds,
                recentTournamentsPerUser: 15,
                cancellationToken: cancellationToken);

            int updatedCount = 0;

            foreach (var player in players)
            {
                bool changed = false;

                if (player.IfpaId.HasValue && discovery.ByIfpaId.TryGetValue(player.IfpaId.Value, out var byIfpa))
                {
                    if (!player.MatchplayUserId.HasValue && byIfpa.MatchplayUserId.HasValue)
                    {
                        player.MatchplayUserId = byIfpa.MatchplayUserId;
                        changed = true;
                    }
                }

                if (!string.IsNullOrWhiteSpace(player.Name) &&
                    discovery.ByName.TryGetValue(player.Name.Trim(), out var byName))
                {
                    if (!player.MatchplayUserId.HasValue && byName.MatchplayUserId.HasValue)
                    {
                        player.MatchplayUserId = byName.MatchplayUserId;
                        changed = true;
                    }

                    if (!player.IfpaId.HasValue && byName.IfpaId.HasValue)
                    {
                        player.IfpaId = byName.IfpaId;
                        changed = true;
                    }
                }

                if (changed)
                {
                    updatedCount++;
                }
            }

            if (updatedCount > 0)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }

            TempData["SyncSuccess"] = $"Scanned {discovery.TournamentsScanned} recent Match Play tournaments and updated {updatedCount} player(s).";
            return RedirectToAction(nameof(RegionRankings));
        }

        [HttpGet("timeout-matchplay")]
        public async Task<IActionResult> TimeOutMatchplay(CancellationToken cancellationToken = default)
        {
            var linkedPlayers = await _db.TimeOutPlayers
                .Where(p => p.MatchplayUserId.HasValue)
                .OrderBy(p => p.Name)
                .ToListAsync(cancellationToken);

            var tasks = linkedPlayers.Select(async player =>
            {
                var events = await _matchplay.GetUserActiveOrPlannedTournaments(
                    player.MatchplayUserId!.Value,
                    cancellationToken);

                return new { Player = player, Events = events };
            });

            var results = await Task.WhenAll(tasks);

            var grouped = results
                .SelectMany(r => r.Events.Select(t => new { r.Player, Tournament = t }))
                .GroupBy(x => x.Tournament.TournamentId)
                .Select(g =>
                {
                    var first = g.First().Tournament;
                    DateTime? parsedStart = DateTime.TryParse(
                        first.StartUtc,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                        out var dt)
                        ? dt
                        : null;

                    return new TimeOutMatchplayTournamentViewModel
                    {
                        TournamentId = first.TournamentId,
                        Name = first.Name,
                        Status = first.Status,
                        StartUtc = parsedStart,
                        Participants = g
                            .Select(x => new TimeOutParticipantSummary
                            {
                                Name = x.Player.Name,
                                IfpaId = x.Player.IfpaId,
                                MatchplayUserId = x.Player.MatchplayUserId!.Value
                            })
                            .DistinctBy(p => p.MatchplayUserId)
                            .OrderBy(p => p.Name)
                            .ToList()
                    };
                })
                .OrderBy(t => string.Equals(t.Status, "started", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(t => t.StartUtc ?? DateTime.MaxValue)
                .ToList();

            ViewBag.LinkedPlayerCount = linkedPlayers.Count;
            ViewBag.TotalPlayerCount = await _db.TimeOutPlayers.CountAsync(cancellationToken);

            return View("TimeOutMatchplay", grouped);
        }

        // 2. Serves the JSON array for DataTables AJAX
        [HttpGet("region-rankings-data")]
        public async Task<IActionResult> GetRegionRankingsData(
            [FromQuery] string regionCode = "IA",
            [FromQuery] int? year = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _ifpaCurrent.GetRegionRankings(regionCode, year, cancellationToken);
                return Ok(response.Standings ?? []);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                int requestedYear = year ?? DateTime.UtcNow.Year;
                return BadRequest(new
                {
                    message = $"No standings data is available for {regionCode.ToUpperInvariant()} in {requestedYear}."
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    message = "Unable to reach the IFPA API right now. Please try again later."
                });
            }
        }

        [HttpGet("player-card/{playerId:int}")]
        public async Task<IActionResult> PlayerCard(
            int playerId,
            [FromQuery] string regionCode = "IA",
            [FromQuery] int? year = null,
            CancellationToken cancellationToken = default)
        {
            int targetYear = year ?? DateTime.UtcNow.Year;
            string normalizedRegion = string.IsNullOrWhiteSpace(regionCode)
                ? "IA"
                : regionCode.Trim().ToUpperInvariant();

            try
            {
                var card = await _ifpaPlayerCard.GetPlayerCard(playerId, normalizedRegion, targetYear, cancellationToken);
                return View("PlayerCard", card);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                ViewBag.ErrorMessage = $"No player card data found for IFPA ID {playerId} ({normalizedRegion}) in {targetYear}.";
                return View("PlayerCard", new IfpaPlayerCardResponse
                {
                    PlayerId = playerId,
                    RegionCode = normalizedRegion,
                    Year = targetYear
                });
            }
        }

        [HttpGet("tournament/{tournamentId:int}")]
        public async Task<IActionResult> Tournament(
            int tournamentId,
            [FromQuery] string? tournamentName = null,
            [FromQuery] string? eventDate = null,
            [FromQuery] int? playerId = null,
            [FromQuery] int? year = null,
            CancellationToken cancellationToken = default)
        {
            ViewBag.TournamentName = tournamentName;
            ViewBag.EventDate = eventDate;
            ViewBag.PlayerId = playerId;
            ViewBag.Year = year;

            try
            {
                var tournamentResults = await _ifpaCurrent.GetTournamentResults(tournamentId, cancellationToken);
                return View("Tournament", tournamentResults);
            }
            catch (HttpRequestException ex) when (
                ex.StatusCode == System.Net.HttpStatusCode.BadRequest ||
                ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                ViewBag.ErrorMessage = $"No results found for {(string.IsNullOrWhiteSpace(tournamentName) ? $"tournament #{tournamentId}" : tournamentName)}.";
                return View("Tournament", new IfpaTournamentResultsResponse
                {
                    TournamentId = tournamentId
                });
            }
        }

        [HttpGet("player/{playerId:int}")]
        public async Task<IActionResult> Player(
            int playerId,
            [FromQuery] int? year = null,
            CancellationToken cancellationToken = default)
        {
            ViewBag.Year = year;

            try
            {
                var details = await _ifpaCurrent.GetPlayerDetails(playerId, cancellationToken);
                return View("Player", details);
            }
            catch (HttpRequestException ex) when (
                ex.StatusCode == System.Net.HttpStatusCode.BadRequest ||
                ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                ViewBag.ErrorMessage = $"No player details found for IFPA ID #{playerId}.";
                return View("Player", new IfpaPlayerDetailsResponse
                {
                    Player = [new IfpaPlayerProfile { PlayerId = playerId }]
                });
            }
        }

        [HttpGet("matchplay-events/{matchplayUserId:int}")]
        public async Task<IActionResult> MatchplayEvents(
            int matchplayUserId,
            [FromQuery] int? ifpaPlayerId = null,
            [FromQuery] string? playerName = null,
            [FromQuery] int? year = null,
            CancellationToken cancellationToken = default)
        {
            ViewBag.MatchplayUserId = matchplayUserId;
            ViewBag.IfpaPlayerId = ifpaPlayerId;
            ViewBag.PlayerName = playerName;
            ViewBag.Year = year;

            var tournaments = await _matchplay.GetUserTournaments(matchplayUserId, 500, cancellationToken);
            return View("MatchplayEvents", tournaments);
        }

        [HttpGet("matchplay-tournament/{tournamentId:int}")]
        public async Task<IActionResult> MatchplayTournament(
            int tournamentId,
            [FromQuery] int? matchplayUserId = null,
            [FromQuery] int? ifpaPlayerId = null,
            [FromQuery] string? playerName = null,
            [FromQuery] int? year = null,
            CancellationToken cancellationToken = default)
        {
            ViewBag.MatchplayUserId = matchplayUserId;
            ViewBag.IfpaPlayerId = ifpaPlayerId;
            ViewBag.PlayerName = playerName;
            ViewBag.Year = year;

            var results = await _matchplay.GetTournamentResults(tournamentId, cancellationToken);
            if (results is null)
            {
                ViewBag.ErrorMessage = $"No Match Play results found for tournament #{tournamentId}.";
                return View("MatchplayTournament", new MatchplayTournamentResultsViewModel
                {
                    TournamentId = tournamentId
                });
            }

            return View("MatchplayTournament", results);
        }

        [HttpGet("upcoming-tournaments")]
        public IActionResult UpcomingTournaments()
        {
            return View("UpcomingTournaments");
        }

        [HttpGet("upcoming-tournaments-data")]
        public async Task<IActionResult> GetUpcomingTournamentsData(
            [FromQuery] int radius = 60,
            [FromQuery] int days = 31,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _ifpaCurrent.GetUpcomingTournaments(
                    radiusMiles: radius,
                    daysAhead: days,
                    cancellationToken: cancellationToken);

                return Ok(response.Tournaments ?? []);
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    message = "Unable to load upcoming tournaments from IFPA right now."
                });
            }
        }
    }
}
