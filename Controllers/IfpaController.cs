using Microsoft.AspNetCore.Mvc;
using Pinissues.Models;

namespace Pinissues.Controllers
{
    [Route("api/ifpa")]
    public class IfpaController : Controller
    {
        private readonly IfpaService _ifpa;

        public IfpaController(IfpaService ifpa)
        {
            _ifpa = ifpa;
        }


        [HttpGet("rankings")]
        public async Task<List<IfpaPlayerRanking>> GetRankings()
        {
            return await _ifpa.GetRankings();
        }
    }
}
