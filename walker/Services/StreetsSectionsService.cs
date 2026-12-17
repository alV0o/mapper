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
}