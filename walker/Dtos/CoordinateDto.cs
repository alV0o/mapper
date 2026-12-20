using NetTopologySuite.Geometries;

namespace walker.Dtos;

public class CoordinateDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public Coordinate ToCoordinate()//чтоб удобно переводить было в обычные координаты
    {
        return new Coordinate(Longitude, Latitude);
    }
}