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
        public async Task<List<IfpaPlayerRanking>> GetRankings()
        {
            return await _ifpa.GetRankings();
        }

        [HttpGet("region-rankings")]
        public async Task<IfpaSeriesStandingsResponse> GetRegionRankings()
        {
            return await _ifpaCurrent.GetRegionRankings();
        }
    }
}
