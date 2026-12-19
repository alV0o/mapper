using walker.Models;

namespace walker.Services;

public class StreetsService
{
    private readonly PostgresContext _context = DbService.Instance.Context;

    public void Add(Street street)
    {
        _context.Add(street);
        _context.SaveChanges();
    }
    
    public void Add(IEnumerable<Street> streets)
    {
        _context.AddRange(streets);
        _context.SaveChanges();
    }
    
    public HashSet<long> GetIds()
    {
        return _context.Streets.Select(street => street.Id).ToHashSet();
    }
}