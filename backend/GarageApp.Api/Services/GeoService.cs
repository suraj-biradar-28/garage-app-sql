namespace GarageApp.Api.Services;

public interface IGeoService
{
    double DistanceKm(double lat1, double lon1, double lat2, double lon2);
    int EstimateMinutes(double distanceKm);
    bool IsWithinArrivalRadius(double lat1, double lon1, double lat2, double lon2, double radiusMeters = 100);
}

/// <summary>
/// Haversine-based distance. Good enough for ranking/ETA estimates and arrival
/// geofencing. Swap for a routing-API-backed implementation (Google Distance
/// Matrix / Directions) if road-accurate distance/ETA is required - the
/// interface is designed so that's a drop-in replacement.
/// </summary>
public class GeoService : IGeoService
{
    private const double EarthRadiusKm = 6371.0;

    public double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusKm * c;
    }

    public int EstimateMinutes(double distanceKm)
    {
        // Assume ~25 km/h average urban driving speed as a fallback estimate.
        const double avgSpeedKmh = 25.0;
        var minutes = (distanceKm / avgSpeedKmh) * 60.0;
        return Math.Max(1, (int)Math.Ceiling(minutes));
    }

    public bool IsWithinArrivalRadius(double lat1, double lon1, double lat2, double lon2, double radiusMeters = 100)
    {
        var distanceMeters = DistanceKm(lat1, lon1, lat2, lon2) * 1000.0;
        return distanceMeters <= radiusMeters;
    }

    private static double ToRad(double deg) => deg * Math.PI / 180.0;
}
