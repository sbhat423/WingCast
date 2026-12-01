namespace WingCast.Models;

public record FlightRecommendationResponse(
    List<RankedFlyingSite> SortedSites,
    string? Error = null
);
