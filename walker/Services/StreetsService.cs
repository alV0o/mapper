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

    public int GetId(long cityId, string streetName)
    {
        return 0;
    }
}