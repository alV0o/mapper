using NetTopologySuite.Geometries;

namespace walker.Dtos;

public class StreetsSectionDto
{
    public long Id { get; set; }

    public long StreetId { get; set; }

    public long StartId { get; set; }

    public long EndId { get; set; }
    
    public double StartLongitude { get; set; }
    
    public double StartLatitude { get; set; }
    
    public double EndLongitude { get; set; }
    
    public double EndLatitude { get; set; }
    
    public bool IsWalked { get; set; }
}