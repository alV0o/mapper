using NetTopologySuite.Geometries;
using walker.Models;

namespace walker.Services;

public static class MapMatchingService
{
    //алгоритмы для map matching
    public static List<StreetsSection> Filter1(List<StreetsSection> sections)
    {
        return sections;
    }
    
    public static List<StreetsSection> Filter2(List<StreetsSection> sections)
    {
        return sections;
    }
    
    public static StreetsSection Filter3(List<StreetsSection> sections)
    {
        return sections[0];
    }
    
    public static Dictionary<long, int> CalculateDistance(List<StreetsSection> sections, Coordinate coordinate)
    {
        var coordX = CoordinateToGeography(coordinate).Item1;
        var coordY =  CoordinateToGeography(coordinate).Item2;

        var weights = new Dictionary<long, int>();
        foreach (var section in sections)
        {
            var firstX = CoordinateToGeography(section.Geometry.StartPoint.Coordinate).Item1;
            var firstY = CoordinateToGeography(section.Geometry.StartPoint.Coordinate).Item2;
            var secondX = CoordinateToGeography(section.Geometry.EndPoint.Coordinate).Item1;
            var secondY = CoordinateToGeography(section.Geometry.EndPoint.Coordinate).Item2;
        }
        
        return new Dictionary<long, int>();//будем возвращать id от секции + вес с этого метода
    }

    public static (double, double) CoordinateToGeography(Coordinate coordinate)
    {
        return (0.0, 0.0);
    }
}