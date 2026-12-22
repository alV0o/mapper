using walker.Models;

namespace walker.Repository;

public class WalkedSectionRepository(PostgresContext context)
{
    private readonly PostgresContext _context = context;

    public void Add(WalkedSection walkedSection)
    {
        _context.WalkedSections.Add(walkedSection);
        _context.SaveChanges();
    }

    public void Add(IEnumerable<WalkedSection> walkedSections)
    {
        _context.WalkedSections.AddRange(walkedSections);
        _context.SaveChanges();
    }

    public List<WalkedSection> Get(int userId)
    {
        return _context.WalkedSections.Where(ws => ws.UserId == userId).ToList();
    }

    public List<long> GetIds(int userId, long cityId)
    {
        return _context.WalkedSections
            .Where(ws => ws.UserId == userId && ws.Section.Street.CityId == cityId)//валидно??
            .Select(s => s.SectionId)
            .ToList();
    }
}