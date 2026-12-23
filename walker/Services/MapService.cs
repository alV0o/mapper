using NetTopologySuite.Geometries;
using walker.Dtos;
using walker.Models;
using walker.Repository;

namespace walker.Services;

public class MapService(
    CityRepository cityRepository,
    StreetRepository streetRepository,
    StreetsSectionRepository streetsSectionRepository,
    WalkedSectionRepository walkedSectionRepository,
    OsmService osmService)
{
    
    //главный метод для инициализации/синхронизации в контроллере
    public async Task<MapResponseDto> SyncMap(MapRequestDto requestDto)
    {
        var coordinates = requestDto.Coordinates.Select(c => c.ToCoordinate()).ToList();
        var result = await GetWalkedSections(requestDto.UserId, requestDto.CityId, coordinates);
        
        MapResponseDto answer = new();
        if (result.CityId == 0) return answer; //если город не найден - сразу возвращаем пустой ответ
        
        if (result.CityId != requestDto.CityId || requestDto.CityId == 0)
        {
            answer.City = new CityDto
            {
                Id = result.CityId,
                Name = cityRepository.GetById(result.CityId).Name,
            };

            answer.MapUrl = $"/api/map/{result.CityId}";
        } 
        else if(!result.SectionIds.SetEquals(requestDto.MatchedSectionIds))
        {
            answer.WalkedSectionIds = result.SectionIds.ToArray();
        }
        return answer;
    }
    
    private async Task<(long CityId, HashSet<long> SectionIds)> GetWalkedSections(int userId, long cityId, List<Coordinate> coordinates)//берем батч сырых координат от юзера 
    {
        HashSet<long> walkedSectionIds = new();//если будет условно 5 координат на одной секции
        
        List<WalkedSection> walkedSections = new();
        long foundCityId = 0;
        long? lastStreetId = null; //id последней пройденной секции
        Coordinate? previousCoordinate = null;
        StreetsSection? previousSection = null;
        foreach (var coordinate in coordinates)
        {
            var candidates = streetsSectionRepository.GetByCoordinate(coordinate, 25);
            if (candidates.Count == 0) //если нет кандидатов в бд - определяем город
            {
                var city = await osmService.GetCity(coordinate.Y, coordinate.X);
                if (city == null) continue;//если координаты вне города - пропускаем координату
                foundCityId = city.Id;
                candidates = streetsSectionRepository.GetByCoordinate(coordinate, 25); //ищем кандидатов с новыми
                                                                                             //полученными данными
            }
            
            if (candidates.Count == 0) continue; //координата не на дороге - переходим к следующей
            
            var foundSection = MapMatchingService.Match(
                candidates,
                coordinate,
                previousCoordinate,
                previousSection);

            if (foundSection == null)
                continue;

            previousCoordinate = coordinate;
            previousSection = foundSection;
            
            lastStreetId = foundSection.StreetId;
            
            if (walkedSectionIds.Add(foundSection.Id))
            {
                walkedSections.Add(
                    new WalkedSection
                    {
                        SectionId = foundSection.Id,
                        UserId = userId,
                        CompletedAt = DateOnly.FromDateTime(DateTime.UtcNow),
                    });
            }
        }

        if (lastStreetId != null)
        {
            foundCityId = streetRepository.GetById(lastStreetId.Value).CityId;
        }
        
        walkedSectionRepository.Add(walkedSections);
        return (foundCityId, walkedSectionIds);
    }
}