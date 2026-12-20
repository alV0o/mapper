using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using walker.Dtos;
using walker.Repository;
using walker.Services;

namespace walker.Controllers
{
    [Route("api/map")]
    [ApiController]
    public class CoordController : ControllerBase
    {
        //тестовый эндпоинт для скачивания карты
        [HttpPost("osm")]
        public async Task<IActionResult> GetOSM(double lat, double lon)
        {
            await OsmService.GetMap(lat, lon);
            return Ok();
        }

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
            WalkedSectionRepository repository = new();
            return Ok(repository.GetIds(userId, cityId));
        }

        [HttpPost("sync")]
        public IActionResult PostSync(MapRequestDto requestDtoDto)
        {
            var response = MapService.SyncMap(requestDtoDto);
            return Ok(response);
        }
    }
}
