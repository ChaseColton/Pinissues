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
        public async Task<IActionResult> GetRegionRankingsData()
        {
            var response = await _ifpaCurrent.GetRegionRankings();

            // DataTables expects a JSON array when dataSrc: '' is used
            return Ok(response.Standings);
        }
    }
}
