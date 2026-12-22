using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using walker.Dtos;
using walker.Models;

namespace walker.Repository;

public class StreetsSectionRepository(PostgresContext context)
{
    private readonly PostgresContext _context = context;

    public void Add(StreetsSection streetsSection)
    {
        _context.Add(streetsSection);
        _context.SaveChanges();
    }

    public void Add(IEnumerable<StreetsSection> streetsSections)
    {
        _context.AddRange(streetsSections);
        _context.SaveChanges();
    }

    public HashSet<(long streetId, long startId, long endId)> GetIds()
    {
        return _context.StreetsSections
            .Select(section => new { section.StreetId, section.StartId, section.EndId })//получаем из бд только 3 этих поля
            .AsEnumerable()//переводим в исчисляемый тип для адекватной работы кортежа
            .Select(section => (section.StreetId, section.StartId, section.EndId))
            .ToHashSet();
    }

    public List<StreetsSection> GetByCoordinate(Coordinate coordinate, int radius)
    {
        return _context.StreetsSections.FromSql(
            $"""
             SELECT * FROM streets_sections
             WHERE st_dwithin(
                   geometry::geography,
                   st_setsrid(
                         st_makepoint({coordinate.X}, {coordinate.Y}),
                         4326
                   )::geography,
                   {radius}
               )
             """)
            .AsNoTracking()//от отслеживания сущностей еф кором (?)
            .ToList();
    }

    public List<StreetsSectionDto> GetByCityId(long cityId)
    {
        return _context.StreetsSections
            .Where(s => s.Street.CityId == cityId)
            .Select(s => new StreetsSectionDto
            {
                Id = s.Id,
                StreetId = s.StreetId,
                StartId = s.StartId,
                EndId = s.EndId,
                StartLongitude = s.Geometry.StartPoint.X,
                StartLatitude = s.Geometry.StartPoint.Y,
                EndLongitude = s.Geometry.EndPoint.X,
                EndLatitude = s.Geometry.EndPoint.Y,
                IsWalked = false
            })
            .ToList();
    }
}