using System.Text;
using System.Text.Json;
using NetTopologySuite.Geometries;
using walker.Models;
using Task = System.Threading.Tasks.Task;

namespace walker.Services;

public class OsmService
{
    private static readonly Uri _address = new Uri("https://maps.vk.com/osm/tools/overpass/api/interpreter");
    private static HttpClient  _client = new();
    public async Task GetMap(double latitude, double longitude)
    {
        var query = FormattableString.Invariant($"""
                    [out:json][timeout:90];
                    
                    is_in({latitude}, {longitude})->.a;
                    area.a[place~"city|town|village|hamlet"]->.searchArea;
                    
                    node(area.searchArea)[place~"city|town|village|hamlet"]->.townNode;
                    
                    way(area.searchArea)["highway"]->.roads;

                    (.townNode; .roads;);
                    out geom;
                    """);

        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "data", query }
        });
        
        var response = await _client.PostAsync(_address, content);

        if (!response.IsSuccessStatusCode)
        {
            File.WriteAllText("error.json", await response.Content.ReadAsStringAsync());
            throw new Exception("Ошибка в получении");
        }
        
        File.WriteAllText("map.json", await response.Content.ReadAsStringAsync());
        
        var data = Encoding.UTF8.GetBytes(await response.Content.ReadAsStringAsync());
        
        ReadOsmAnswer(data);
    }

    private void ReadOsmAnswer(byte[] data) //читать не весь json документ разом, а построчно 
    {
        Utf8JsonReader reader = new(data);
        //про типы tokentype - https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsontokentype?view=net-10.0#definition
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName && reader.GetString() == "elements") break;
        }

        long cityId = 0;
        CitiesService citiesService = new();
        StreetsService streetsService = new();
        StreetsSectionsService  streetsSectionsService = new();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) continue;

            if (reader.TokenType == JsonTokenType.StartObject)
            {
                using var jsonDocument = JsonDocument.ParseValue(ref reader); //получает весь объект до закрывающей скобки
                var element =  jsonDocument.RootElement;
                if (element.GetProperty("type").GetString() == "node") //в мск проблема с нодами поселков внутри мск!!! (в екб такого нет)
                {
                    cityId = element.GetProperty("id").GetInt64();
                    citiesService.Add(
                        new City{
                            Id = element.GetProperty("id").GetInt64(),
                            Name = element.GetProperty("tags").GetProperty("name").GetString(),
                        }
                    );
                } else if (element.GetProperty("type").GetString() == "way")
                {
                    string streetName;

                    if (element.GetProperty("tags").TryGetProperty("name", out var name))
                    {
                        streetName = name.GetString();
                    }
                    else
                    {
                        streetName = "UNKNOWN";
                    }
                    streetsService.Add(
                        new Street
                        {
                            Id =  element.GetProperty("id").GetInt64(),
                            CityId = cityId,
                            Name = streetName
                        }
                    );

                    var coordinates = element.GetProperty("geometry");
                    for (int i = 1; i < element.GetProperty("geometry").GetArrayLength(); i++)
                    {
                        var first_coord = new Coordinate();
                        first_coord.X = coordinates[i - 1].GetProperty("lon").GetDouble();
                        first_coord.Y = coordinates[i - 1].GetProperty("lat").GetDouble();
                        
                        var second_coord = new Coordinate();
                        second_coord.X = coordinates[i].GetProperty("lon").GetDouble();
                        second_coord.Y = coordinates[i].GetProperty("lat").GetDouble();

                        var lineString = new LineString(new []{ first_coord, second_coord}); //добавляем коорды в отрезок линии
                        lineString.SRID = 4326;
                        
                        streetsSectionsService.Add(
                            new StreetsSection
                            {
                                StreetId = element.GetProperty("id").GetInt64(),
                                Geometry = lineString,
                            }
                        );
                    }
                    
                }
            }
        }
    }
}