using walker.Models;

namespace walker.Services;

public class DbService
{
    private PostgresContext _context;
    public PostgresContext Context =>  _context;
    private static DbService? _instance;

    public static DbService Instance
    {
        get
        {
            if (_instance == null)
                _instance = new DbService();
            return _instance;
        }
    }

    private DbService()
    {
        _context = new PostgresContext();
    }
}