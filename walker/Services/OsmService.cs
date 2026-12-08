namespace walker.Services;

public class OsmService
{
    void GetMap(double latitude, double longitude)
    {
        var query = $"""
                    [out:json][timeout:90];
                    
                    is_in({latitude}, {longitude})->.a;
                    area.a[place~"city|town"]->.searchArea;
                    
                    node(area.searchArea)[place~"city|town"]->.townNode;
                    
                    way(area.searchArea)["highway"]->.roads;

                    (.townNode; .roads;);
                    out geom;
                    """;
        
        
    }
}