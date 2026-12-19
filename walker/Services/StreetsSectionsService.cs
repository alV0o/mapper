using walker.Models;

namespace walker.Services;

public class StreetsSectionsService
{
    private readonly PostgresContext _context = DbService.Instance.Context;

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
}