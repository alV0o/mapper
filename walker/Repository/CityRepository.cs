using walker.Models;

namespace walker.Repository;

public class CityRepository(PostgresContext context)
{
    private readonly PostgresContext _context = context;

    public void Add(City city)
    {
        _context.Add(city);
        _context.SaveChanges();
    }
    
    public HashSet<long> GetIds()
    {
        return _context.Cities.Select(city => city.Id).ToHashSet();
    }

    public City? GetById(long id)
    {
        return _context.Cities.FirstOrDefault(c => c.Id == id);
    }
}