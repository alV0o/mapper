using walker.Models;

namespace walker.Repository;

public class CityRepository
{
    private readonly PostgresContext _context = DbContext.Instance.Context;

    public void Add(City city)
    {
        _context.Add(city);
        _context.SaveChanges();
    }
    
    public HashSet<long> GetIds()
    {
        return _context.Cities.Select(city => city.Id).ToHashSet();
    }

    public City GetById(long id)
    {
        return _context.Cities.First(c => c.Id == id);
    }
}