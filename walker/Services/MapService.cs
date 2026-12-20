using NetTopologySuite.Geometries;
using walker.Dtos;
using walker.Models;
using walker.Repository;

namespace walker.Services;

public static class MapService
{
    //главный метод для инициализации в контроллере
    public static MapResponseDto SyncMap(MapRequestDto requestDto)
    {
        if (requestDto.Coordinates.Count == 0) throw new Exception("User coordinates are empty");
        var coordinates = requestDto.Coordinates.Select(c => c.ToCoordinate()).ToList();
        var walkedSectionIds = GetWalkedSections(requestDto.UserId, coordinates, out long cityId);
        
        MapResponseDto answer = new();
        CityRepository cityRepository = new();
        
        if (cityId != requestDto.CityId)
        {
            answer.City = new CityDto
            {
                Id = cityId,
                Name = cityRepository.GetById(cityId).Name,
            };
            answer.MapUrl = $"/api/map/{cityId}";
        } 
        else if(!walkedSectionIds.SetEquals(requestDto.MatchedSectionIds))
        {
            answer.WalkedSectionIds = walkedSectionIds.ToArray();
        }
        return answer;
    }
    
    private static HashSet<long> GetWalkedSections(int userId, List<Coordinate> coordinates, out long cityId)//берем батч сырых координат от юзера 
    {
        HashSet<long> walkedSectionIds = new();//если будет условно 5 координат на одной секции
        
        StreetsSectionRepository  streetsSectionRepository = new();
        StreetRepository streetRepository = new();
        WalkedSectionRepository walkedSectionRepository = new();

        List<WalkedSection> walkedSections = new();
        cityId = 0;
        foreach (var coordinate in coordinates)
        {
            var candidates = streetsSectionRepository.GetByCoordinate(coordinate, 25);
            
            MapMatchingService.Filter1(candidates);
            MapMatchingService.Filter2(candidates);
            var foundSection = MapMatchingService.Filter3(candidates);

            cityId = streetRepository.GetById(foundSection.StreetId).CityId;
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
        
        walkedSectionRepository.Add(walkedSections);
        return walkedSectionIds;
    }
}