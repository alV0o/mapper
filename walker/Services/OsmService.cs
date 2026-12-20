using System.IO.Compression;
using System.Text;
using System.Text.Json;
using NetTopologySuite.Geometries;
using walker.Models;
using walker.Repository;
using Task = System.Threading.Tasks.Task;

namespace walker.Services;

public static class OsmService
{
    private static readonly Uri _address = new Uri("https://maps.vk.com/osm/tools/overpass/api/interpreter");
    private static HttpClient  _client = new();
    public static async Task GetMap(double latitude, double longitude)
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
            throw new Exception("Error loading map");
        }
        
        File.WriteAllText("map.json", await response.Content.ReadAsStringAsync());
        
        var data = Encoding.UTF8.GetBytes(await response.Content.ReadAsStringAsync());
        
        long cityId = ReadOsmAnswer(data);
        
        if (cityId == 0) throw new Exception("City not found");
        await CreateJsonMap(cityId);
    }

    private static long ReadOsmAnswer(byte[] data) //читать не весь json документ разом, а построчно 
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
        
        //репозитории
        CityRepository cityRepository = new();
        StreetRepository streetRepository = new();
        StreetsSectionRepository  streetsSectionRepository = new();

        //уже лежат в бд
        var citiesInDb = cityRepository.GetIds();
        var streetsInDb = streetRepository.GetIds();
        var sectionsInDb = streetsSectionRepository.GetIds();
        while (reader.Read())
        {
            if (streets.Count >= 1000 || sections.Count >= 5000)
            {
                streetRepository.Add(streets);
                streetsSectionRepository.Add(sections);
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
                        cityRepository.Add(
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
            streetRepository.Add(streets);
            streetsSectionRepository.Add(sections);
            streets.Clear();
            sections.Clear();
        }

        return cityId;
    }

    private static async Task CreateJsonMap(long cityId)
    {
        StreetsSectionRepository repository = new();
        
        var sections = repository.GetByCityId(cityId);
        
        Directory.CreateDirectory("Maps");
        string path = Path.Combine("Maps", $"{cityId}.json.gz");
        string tempPath = path + ".temp"; //путь для временного файла для защиты при сбоях (чтобы не использовать некорректный файл)

        await using (var file = File.Create(tempPath))
        {
            await using (var gzip = new GZipStream(file, CompressionMode.Compress))
            {
                await JsonSerializer.SerializeAsync(gzip, sections);
            }
        }
        
        File.Move(tempPath, path, true);
    }
}