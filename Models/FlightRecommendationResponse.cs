namespace WingCast.Models;

public record FlightRecommendationResponse(
    List<RankedFlyingSite> SortedSites
);