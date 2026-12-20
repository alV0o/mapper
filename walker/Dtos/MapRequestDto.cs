using NetTopologySuite.Geometries;

namespace walker.Dtos;

public class MapRequestDto
{
    public int UserId { get; set; }
    public long CityId { get; set; }
    public List<CoordinateDto> Coordinates { get; set; } = new();
    public List<long> MatchedSectionIds { get; set; } = new();
}