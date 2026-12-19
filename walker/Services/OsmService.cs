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
        List<Street> streets = new();//батч для коммита в бд дорог
        List<StreetsSection> sections = new();//батч для коммита в бд секций
        
        //сервисы
        CitiesService citiesService = new();
        StreetsService streetsService = new();
        StreetsSectionsService  streetsSectionsService = new();

        //уже лежат в бд
        var citiesInDb = citiesService.GetIds();
        var streetsInDb = streetsService.GetIds();
        var sectionsInDb = streetsSectionsService.GetIds();
        while (reader.Read())
        {
            if (streets.Count >= 1000 || sections.Count >= 5000)
            {
                streetsService.Add(streets);
                streetsSectionsService.Add(sections);
                streets.Clear();
                sections.Clear();
            }
            
            if (reader.TokenType == JsonTokenType.EndObject) continue;

            if (reader.TokenType == JsonTokenType.StartObject)
            {
                using var jsonDocument = JsonDocument.ParseValue(ref reader); //получает весь объект до закрывающей скобки
                var element =  jsonDocument.RootElement;
                if (element.GetProperty("type").GetString() == "node") //в мск проблема с нодами поселков внутри мск!!! (в екб такого нет)
                {
                    cityId = element.GetProperty("id").GetInt64();
                    if (citiesInDb.Add(cityId)){
                        citiesService.Add(
                            new City
                            {
                                Id = element.GetProperty("id").GetInt64(),
                                Name = element.GetProperty("tags").GetProperty("name").GetString(),
                            }
                        );
                    }
                } else if (element.GetProperty("type").GetString() == "way")
                {
                    string streetName;

                    //проверка на безымянную дорогу
                    if (element.GetProperty("tags").TryGetProperty("name", out var name))
                    {
                        streetName = name.GetString();
                    }
                    else
                    {
                        streetName = "UNKNOWN";
                    }
                    //добавления дороги
                    if (streetsInDb.Add(element.GetProperty("id").GetInt64()))
                    {
                        streets.Add(
                            new Street
                            {
                                Id = element.GetProperty("id").GetInt64(),
                                CityId = cityId,
                                Name = streetName
                            }
                        );
                    }

                    //добавление секций по дороге
                    var coordinates = element.GetProperty("geometry");
                    var nodes =  element.GetProperty("nodes");
                    for (int i = 1; i < element.GetProperty("geometry").GetArrayLength(); i++)
                    {
                        var firstCoord = new Coordinate();
                        firstCoord.X = coordinates[i - 1].GetProperty("lon").GetDouble();
                        firstCoord.Y = coordinates[i - 1].GetProperty("lat").GetDouble();
                        long firstId = nodes[i - 1].GetInt64();
                        
                        var secondCoord = new Coordinate();
                        secondCoord.X = coordinates[i].GetProperty("lon").GetDouble();
                        secondCoord.Y = coordinates[i].GetProperty("lat").GetDouble();
                        long secondId = nodes[i].GetInt64();

                        var lineString = new LineString(new []{ firstCoord, secondCoord}); //добавляем коорды в отрезок линии
                        lineString.SRID = 4326;

                        if (sectionsInDb.Add((element.GetProperty("id").GetInt64(), firstId, secondId)))
                        {
                            sections.Add(
                                new StreetsSection
                                {
                                    StreetId = element.GetProperty("id").GetInt64(),
                                    StartId = firstId,
                                    EndId = secondId,
                                    Geometry = lineString,
                                }
                            );
                        }
                    }
                    
                }
            }
        }
        if (streets.Count > 0 || sections.Count > 0)
        {
            streetsService.Add(streets);
            streetsSectionsService.Add(sections);
            streets.Clear();
            sections.Clear();
        }
    }
}