using walker.Models;

namespace walker.Repository;

public class StreetRepository(PostgresContext context)
{
    private readonly PostgresContext _context = context;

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

    public Street GetById(long id)
    {
        return _context.Streets.First(street => street.Id == id);
    }
}