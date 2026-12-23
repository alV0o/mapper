using NetTopologySuite.Geometries;
using walker.Models;

namespace walker.Services;

public static class MapMatchingService
{
    //перевод географических координат в метрические
    public static (double X, double Y) ToMeters(Coordinate point, Coordinate origin)
    {
        const double earthRadius = 6371000;
        const double degToRad = Math.PI / 180;

        double deltaLongitude = (point.X - origin.X) * degToRad;
        double deltaLatitude = (point.Y - origin.Y) * degToRad;

        double x = earthRadius * deltaLongitude
            * Math.Cos(origin.Y * degToRad);

        double y = earthRadius * deltaLatitude;

        return (x, y);
    }

    //кратчайшее расстояние от пользователя до секции
    public static double CalculateDistance(StreetsSection section, Coordinate userCoord)
    {
        var a = ToMeters(section.Geometry.StartPoint.Coordinate, userCoord);
        var b = ToMeters(section.Geometry.EndPoint.Coordinate, userCoord);

        double dx = b.X - a.X;
        double dy = b.Y - a.Y;

        double lengthSquared = dx * dx + dy * dy; 
        
        //заащита от секции нулевой длины
        if (lengthSquared < 0.000001) return Math.Sqrt(a.X * a.X + a.Y * a.Y);

        //коэффициент проекции точки на прямую
        double t = -(a.X * dx + a.Y * dy) / lengthSquared;

        //ограничиваем проекцию границами секции
        t = Math.Clamp(t, 0, 1);

        double projectionX = a.X + t * dx;
        double projectionY = a.Y + t * dy;

        double distance = Math.Sqrt(projectionX * projectionX + projectionY * projectionY);

        return distance;
    }

    //штраф за несовпадение направления движения
    public static double CalculateDirectionPenalty(StreetsSection section, Coordinate previous, Coordinate current)
    {
        var movement = ToMeters(current, previous);

        var a = ToMeters(section.Geometry.StartPoint.Coordinate, previous);

        var b = ToMeters(section.Geometry.EndPoint.Coordinate, previous);

        double dx = b.X - a.X;
        double dy = b.Y - a.Y;

        double movementLength = Math.Sqrt(movement.X * movement.X + movement.Y * movement.Y);

        double sectionLength = Math.Sqrt(dx * dx + dy * dy);

        //при небольшом перемещении направление не надежно
        if (movementLength < 5 || sectionLength < 0.001) return 0;

        //косинус угла между векторами
        double cos = (movement.X * dx + movement.Y * dy) / (movementLength * sectionLength);

        //движение возможно в обе стороны
        cos = Math.Clamp(Math.Abs(cos), 0, 1);

        return 1 - cos;
    }

    //штраф за отсутствие связи с предыдущей секцией
    public static double CalculateConnectivityPenalty(StreetsSection current, StreetsSection previous)
    {
        if (current.Id == previous.Id) return 0;

        if (current.StartId == previous.StartId || current.StartId == previous.EndId ||
            current.EndId == previous.StartId || current.EndId == previous.EndId) return 0;

        return 1;
    }

    //выбор наиболее вероятной секции
    public static StreetsSection? Match(
        List<StreetsSection> candidates,
        Coordinate currentCoordinate,
        Coordinate? previousCoordinate,
        StreetsSection? previousSection)
    {
        StreetsSection? bestSection = null;

        double bestScore = double.MaxValue;

        foreach (var section in candidates)
        {
            double distance = CalculateDistance(section, currentCoordinate);

            double directionPenalty = 0;
            double connectivityPenalty = 0;

            if (previousCoordinate != null)
            {
                directionPenalty = CalculateDirectionPenalty(section, previousCoordinate, currentCoordinate);
            }

            if (previousSection != null)
            {
                connectivityPenalty = CalculateConnectivityPenalty(section, previousSection);
            }

            //итоговая оценка кандидата
            double score = distance + directionPenalty * 8 + connectivityPenalty * 5;

            if (score < bestScore)
            {
                bestScore = score;
                bestSection = section;
            }
        }

        return bestSection;
    }
}