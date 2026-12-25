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
        public IfpaController(IfpaService ifpa, IfpaServiceCurrent ifpaCurrent)
        {
            _ifpa = ifpa;
            _ifpaCurrent = ifpaCurrent;
        }


        [HttpGet("rankings")]
        public async Task<IActionResult> GetRankings()
        {
            var rankings = await _ifpa.GetRankings();
            return Ok(rankings);   // DataTables reads this JSON array
        }



        // 1. Serves the HTML page (e.g., /ifpa/region-rankings)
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
    }
}
