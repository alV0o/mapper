using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using walker.Dtos;
using walker.Repository;
using walker.Services;

namespace walker.Controllers
{
    [Route("api/map")]
    [ApiController]
    public class CoordController(
        MapService mapService,
        OsmService osmService,
        WalkedSectionRepository walkedSectionRepository) : ControllerBase
    {
        [HttpGet("{cityId:long}")]
        public IActionResult GetMap([FromRoute] long cityId)
        {
            string path = Path.GetFullPath(Path.Combine("Maps", $"{cityId}.json.gz"));
            
            if (!System.IO.File.Exists(path))
                return NotFound();
            
            return PhysicalFile(path, "application/gzip", $"{cityId}.json.gz");//находит на диске файл
        }

        [HttpGet("{cityId:long}/walked")]
        public IActionResult GetWalked([FromRoute]long cityId, int userId)
        {
            return Ok(walkedSectionRepository.GetIds(userId, cityId));
        }

        [HttpPost("sync")]
        public async Task<IActionResult> PostSync(MapRequestDto requestDto)
        {
            if (requestDto.Coordinates.Count == 0) return BadRequest("User coordinates are empty");
            
            var response = await mapService.SyncMap(requestDto);
            return Ok(response);
        }
    }
}
