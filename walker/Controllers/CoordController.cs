using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using walker.Services;

namespace walker.Controllers
{
    [Route("api/map")]
    [ApiController]
    public class CoordController : ControllerBase
    {
        [HttpPost("osm")]
        public async Task<IActionResult> GetOSM(double lat, double lon)
        {
            OsmService osmService = new();
            await osmService.GetMap(lat, lon);
            return Ok();
        }
    }
}
