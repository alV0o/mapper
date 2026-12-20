using walker.Models;

namespace walker.Services;

public static class MapMatchingService
{
    //алгоритмы для map matching
    public static List<StreetsSection> Filter1(List<StreetsSection> sections)
    {
        return sections;
    }
    
    public static List<StreetsSection> Filter2(List<StreetsSection> sections)
    {
        return sections;
    }
    
    public static StreetsSection Filter3(List<StreetsSection> sections)
    {
        return sections[0];
    }
}