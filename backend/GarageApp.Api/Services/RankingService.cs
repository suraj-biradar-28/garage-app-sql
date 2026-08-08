using GarageApp.Api.DTOs;

namespace GarageApp.Api.Services;

public interface IRankingService
{
    List<GarageCardDto> RankAndTake(List<GarageCardDto> garages, int take = 20);
}

/// <summary>
/// Score = CompletedServices*0.5 + Rating*0.2 + Distance*0.2 + Availability*0.1
/// All components are min-max normalized across the candidate set before weighting,
/// per spec section 22. Distance is inverted (closer = higher score).
/// </summary>
public class RankingService : IRankingService
{
    private const double WeightCompleted = 0.50;
    private const double WeightRating = 0.20;
    private const double WeightDistance = 0.20;
    private const double WeightAvailability = 0.10;

    public List<GarageCardDto> RankAndTake(List<GarageCardDto> garages, int take = 20)
    {
        if (garages.Count == 0) return garages;

        double minCompleted = garages.Min(g => g.CompletedServices);
        double maxCompleted = garages.Max(g => g.CompletedServices);
        double minRating = garages.Min(g => g.Rating);
        double maxRating = garages.Max(g => g.Rating);
        double minDistance = garages.Min(g => g.DistanceKm);
        double maxDistance = garages.Max(g => g.DistanceKm);
        double minAvail = garages.Min(g => g.AvailableCapacity);
        double maxAvail = garages.Max(g => g.AvailableCapacity);

        double Normalize(double value, double min, double max, bool invert = false)
        {
            if (max - min < 1e-9) return 1.0; // all equal -> neutral full score
            var n = (value - min) / (max - min);
            return invert ? 1.0 - n : n;
        }

        var scored = garages.Select(g => new
        {
            Garage = g,
            Score =
                WeightCompleted * Normalize(g.CompletedServices, minCompleted, maxCompleted) +
                WeightRating * Normalize(g.Rating, minRating, maxRating) +
                WeightDistance * Normalize(g.DistanceKm, minDistance, maxDistance, invert: true) +
                WeightAvailability * Normalize(g.AvailableCapacity, minAvail, maxAvail)
        })
        .OrderByDescending(x => x.Score)
        .Take(take)
        .Select(x => x.Garage)
        .ToList();

        return scored;
    }
}
