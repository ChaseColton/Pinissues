using Microsoft.AspNetCore.Mvc;
using Pinissues.Models;
using Pinissues.Services;

namespace Pinissues.Controllers
{
    [Route("api/ifpa")]
    public class IfpaController : Controller
    {
        private readonly IfpaService _ifpa;
        private readonly IfpaServiceCurrent _ifpaCurrent;
        private readonly IfpaPlayerCardService _ifpaPlayerCard;
        private readonly MatchplayService _matchplay;

        public IfpaController(
            IfpaService ifpa,
            IfpaServiceCurrent ifpaCurrent,
            IfpaPlayerCardService ifpaPlayerCard,
            MatchplayService matchplay)
        {
            _ifpa = ifpa;
            _ifpaCurrent = ifpaCurrent;
            _ifpaPlayerCard = ifpaPlayerCard;
            _matchplay = matchplay;
        }

        [HttpGet("rankings")]
        public async Task<IActionResult> GetRankings()
        {
            var rankings = await _ifpa.GetRankings();
            return Ok(rankings);   // DataTables reads this JSON array
        }

        // 1. Serves the HTML page (e.g., /api/ifpa/region-rankings)
        [HttpGet("region-rankings")]
        public IActionResult RegionRankings()
        {
            return View("RegionRankings");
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
