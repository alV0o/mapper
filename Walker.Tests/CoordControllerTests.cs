using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using walker.Controllers;

namespace Walker.Tests;

public class CoordControllerTests
    : IClassFixture<WebApplicationFactory<CoordController>>
{
    private readonly HttpClient _client;

    //поднимает asp без выхода в сеть
    public CoordControllerTests(WebApplicationFactory<CoordController> factory)
    {
        _client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });
    }

    // Получение существующей карты
    [Fact]
    public async Task GetMap_ExistingCity_ReturnsOk()
    {
        Directory.CreateDirectory("Maps");

        long cityId = Random.Shared.NextInt64(
            1000000000000, 2000000000000);

        string path = Path.Combine("Maps", $"{cityId}.json.gz");

        using (var file = File.Open(path, FileMode.CreateNew))
        using (var gzip = new GZipStream(file, CompressionMode.Compress))
        {
            gzip.Write("[]"u8);
        }

        try
        {
            var response = await _client.GetAsync($"/api/map/{cityId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/gzip",
                response.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Получение несуществующей карты
    [Fact]
    public async Task GetMap_UnknownCity_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/map/-1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Некорректный идентификатор города
    [Fact]
    public async Task GetMap_InvalidCityId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/map/abc");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Отправка пустого массива координат
    [Fact]
    public async Task SyncMap_EmptyCoordinates_ReturnsBadRequest()
    {
        var request = new
        {
            userId = 1,
            cityId = 0,
            coordinates = Array.Empty<object>(),
            matchedSectionIds = Array.Empty<long>()
        };

        var response = await _client.PostAsJsonAsync(
            "/api/map/sync", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Некорректный тип данных координаты
    [Fact]
    public async Task SyncMap_InvalidCoordinate_ReturnsBadRequest()
    {
        var request = new
        {
            userId = 1,
            cityId = 0,
            coordinates = new[]
            {
                new
                {
                    latitude = "abc",
                    longitude = 60.605
                }
            },
            matchedSectionIds = Array.Empty<long>()
        };

        var response = await _client.PostAsJsonAsync(
            "/api/map/sync", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Некорректный идентификатор пользователя
    [Fact]
    public async Task GetWalked_InvalidUserId_ReturnsBadRequest()
    {
        var response = await _client.GetAsync(
            "/api/map/27503892/walked?userId=abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}