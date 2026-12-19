using walker.Models;

namespace walker.Services;

public class CitiesService
{
    private readonly PostgresContext _context = DbService.Instance.Context;

    public void Add(City city)
    {
        _context.Add(city);
        _context.SaveChanges();
    }
    
    public HashSet<long> GetIds()
    {
        return _context.Cities.Select(city => city.Id).ToHashSet();
    }
}