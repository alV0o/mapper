using System.IO.Compression;
using System.Text;
using System.Text.Json;
using NetTopologySuite.Geometries;
using walker.Dtos;
using walker.Models;
using walker.Repository;
using Task = System.Threading.Tasks.Task;

namespace walker.Services;

public class OsmService(
    CityRepository cityRepository,
    StreetRepository streetRepository,
    StreetsSectionRepository streetsSectionRepository)
{
    private static readonly Uri _address = new Uri("https://maps.vk.com/osm/tools/overpass/api/interpreter");
    private static HttpClient  _client = new();

    private async Task GetMap(long cityId, long areaId, string areaType)
    {
        var query = FormattableString.Invariant($"""
                         [out:json][timeout:90];

                         {areaType}({areaId})->.searchArea;

                         way(area.searchArea)["highway"];

                         out geom;
                         """);

        var json = await SendQuery(query);
        
        File.WriteAllText("map.json", json);
        
        var data = Encoding.UTF8.GetBytes(json);
        
        ImportRoads(data, cityId);
        await CreateJsonMap(cityId);
    }

    private void ImportRoads(byte[] data, long cityId) 
    {
        Utf8JsonReader reader = new(data);//читать не весь json документ разом, а построчно 
        //про типы tokentype - https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsontokentype?view=net-10.0#definition
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName && reader.GetString() == "elements") break;
        }
        
        List<Street> streets = new();//батч для коммита в бд дорог
        List<StreetsSection> sections = new();//батч для коммита в бд секций

        //уже лежат в бд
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
                //в мск проблема с нодами поселков внутри мск!!! (в екб такого нет)
                if (element.GetProperty("type").GetString() == "way")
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
    }

    private async Task CreateJsonMap(long cityId)
    {
        
        var sections = streetsSectionRepository.GetByCityId(cityId);
        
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

    public async Task<CityDto?> GetCity(double latitude, double longitude)
    {
        var query = FormattableString.Invariant($"""
                         [out:json][timeout:90];

                         is_in({latitude}, {longitude})->.a;
                         area.a[place~"city|town|village|hamlet"]->.searchArea;

                         node(area.searchArea)[place~"city|town|village|hamlet"]->.townNode;

                         (.searchArea; .townNode;);
                         out tags;
                         """);

        var json = await SendQuery(query);
        
        File.WriteAllText("city.json", json);
        
        using JsonDocument doc = JsonDocument.Parse(json);
        var elements = doc.RootElement.GetProperty("elements");
        if (elements.GetArrayLength() == 0) return null;
        
        JsonElement? cityNode = null;
        JsonElement? cityArea = null;

        foreach (var element in elements.EnumerateArray())
        {
            var type = element.GetProperty("type").GetString();
            if (type == "node") cityNode = element;
            if (type == "area" || type == "way") cityArea = element;
        }
        
        if (cityNode == null || cityArea == null) return null;

        long cityId = cityNode.Value.GetProperty("id").GetInt64();
        long areaId = cityArea.Value.GetProperty("id").GetInt64();
        
        string cityName = cityNode.Value.GetProperty("tags").GetProperty("name").GetString();
        string areaType = cityArea.Value.GetProperty("type").GetString(); //для определения параметра по которому ищем дороги
                                                                          //в определенном НП(по way или по area)

        if (cityRepository.GetById(cityId) == null)
        {
            cityRepository.Add(new City
            {
                Id = cityId,
                Name = cityName
            });
        }
        
        if (!File.Exists(Path.Combine("Maps", $"{cityId}.json.gz")))//для исключения проблем с оборванной загрузкой данных в бд
                                                                    //(наличие файла - гарант, что город полноценно лежит в бд)
        {
            await GetMap(cityId, areaId, areaType);
        }
        
        return new CityDto
        {
            Id = cityId,
            Name = cityName,
        };
    }
    
    private async Task<string> SendQuery(string query)
    {
        for (int i = 0; i < 4; i++) //4 раза к osm отправляет запрос чтобы все отработало 
        {
            using var content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    { "data", query }
                });

            using var response = await _client.PostAsync(_address, content);

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadAsStringAsync();

            //если запросы 400+ то исключение
            if ((int)response.StatusCode != 429 && (int)response.StatusCode < 500)
                response.EnsureSuccessStatusCode();

            //увеличивает дилей между запросами 
            if (i < 3)
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, i)));
        }

        throw new Exception("Overpass API недоступен");
    }
}