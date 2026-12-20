using walker.Models;

namespace walker.Dtos;

//переименовать бы
public class MapResponseDto
{
    public string? MapUrl { get; set; } //если город поменялся -> ссылка на архив с файлом карты
    public CityDto? City { get; set; } //если город поменялся -> отправляем данные по новому городу
    public long[]? WalkedSectionIds { get; set; } //если город не поменялся и массивы с предварительными результатами от клиента не совпали
                                                  //-> отправляем id секций для закрашивания
}