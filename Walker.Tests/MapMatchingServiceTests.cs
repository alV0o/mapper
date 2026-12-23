using NetTopologySuite.Geometries;
using walker.Models;
using walker.Services;

namespace Walker.Tests;

public class MapMatchingServiceTests
{
    // Создание тестовой секции
    private StreetsSection CreateSection(
        double x1, double y1, double x2, double y2)
    {
        return new StreetsSection
        {
            Geometry = new LineString(new[]
            {
                new Coordinate(x1, y1),
                new Coordinate(x2, y2)
            })
        };
    }

    // Совпадающие координаты
    [Fact]
    public void ToMeters_SameCoordinates_ReturnsZero()
    {
        var point = new Coordinate(60.6, 56.8);

        var result = MapMatchingService.ToMeters(point, point);

        Assert.Equal(0, result.X);
        Assert.Equal(0, result.Y);
    }

    // Пользователь находится посередине секции
    [Fact]
    public void CalculateDistance_MiddleOfSection_ReturnsZero()
    {
        var section = CreateSection(60.6, 56.8, 60.602, 56.8);
        var user = new Coordinate(60.601, 56.8);

        double distance = MapMatchingService.CalculateDistance(section, user);

        Assert.Equal(0, distance, 5);
    }

    // Пользователь находится за концом секции
    [Fact]
    public void CalculateDistance_AfterSection_ReturnsPositiveDistance()
    {
        var section = CreateSection(60.6, 56.8, 60.602, 56.8);
        var user = new Coordinate(60.603, 56.8);

        double distance = MapMatchingService.CalculateDistance(section, user);
        
        Assert.True(distance > 0);
    }

    // Направление движения совпадает с направлением секции
    [Fact]
    public void DirectionPenalty_SameDirection_ReturnsZero()
    {
        var section = CreateSection(60.6, 56.8, 60.602, 56.8);

        var previous = new Coordinate(60.6, 56.8);
        var current = new Coordinate(60.601, 56.8);

        var result = MapMatchingService.CalculateDirectionPenalty(
            section, previous, current);

        Assert.Equal(0, result, 5);
    }

    // Движение перпендикулярно секции
    [Fact]
    public void DirectionPenalty_Perpendicular_ReturnsOne()
    {
        var section = CreateSection(60.6, 56.8, 60.602, 56.8);

        var previous = new Coordinate(60.6, 56.8);
        var current = new Coordinate(60.6, 56.801);

        var result = MapMatchingService.CalculateDirectionPenalty(
            section, previous, current);

        Assert.Equal(1, result, 5);
    }

    // Секции имеют общую точку
    [Fact]
    public void ConnectivityPenalty_Connected_ReturnsZero()
    {
        var first = new StreetsSection
        {
            Id = 1, StartId = 10, EndId = 20
        };

        var second = new StreetsSection
        {
            Id = 2, StartId = 20, EndId = 30
        };

        var result = MapMatchingService
            .CalculateConnectivityPenalty(first, second);

        Assert.Equal(0, result);
    }

    // Секции не имеют общих точек
    [Fact]
    public void ConnectivityPenalty_NotConnected_ReturnsOne()
    {
        var first = new StreetsSection
        {
            Id = 1, StartId = 10, EndId = 20
        };

        var second = new StreetsSection
        {
            Id = 2, StartId = 30, EndId = 40
        };

        var result = MapMatchingService
            .CalculateConnectivityPenalty(first, second);

        Assert.Equal(1, result);
    }

    // Отсутствие кандидатов
    [Fact]
    public void Match_EmptyCandidates_ReturnsNull()
    {
        var candidates = new List<StreetsSection>();
        var user = new Coordinate(60.6, 56.8);

        var result = MapMatchingService.Match(
            candidates, user, null, null);

        Assert.Null(result);
    }

    // Выбор ближайшей секции
    [Fact]
    public void Match_TwoCandidates_ReturnsNearest()
    {
        var first = CreateSection(60.6, 56.8, 60.602, 56.8);
        var second = CreateSection(60.6, 56.8002, 60.602, 56.8002);

        first.Id = 1;
        second.Id = 2;

        var user = new Coordinate(60.601, 56.80001);

        var candidates = new List<StreetsSection>
        {
            second, first
        };

        var result = MapMatchingService.Match(
            candidates, user, null, null);

        Assert.Same(first, result);
    }
}