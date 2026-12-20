using walker.Models;

namespace walker.Repository;

public class DbContext
{
    private PostgresContext _context;
    public PostgresContext Context =>  _context;
    private static DbContext? _instance;

    public static DbContext Instance
    {
        get
        {
            if (_instance == null)
                _instance = new DbContext();
            return _instance;
        }
    }

    private DbContext()
    {
        _context = new PostgresContext();
    }
}