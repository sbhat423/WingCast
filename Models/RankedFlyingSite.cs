namespace WingCast.Models;
public record RankedFlyingSite(
    string SiteName,
    double DistanceKm,
    int SuitabilityScore, // 0 to 100
    string FlightRating,  // e.g., "Optimal", "Marginal", "Blown Out / Cross"
    string WindSummary,   // e.g., "14 kts SW (Gusts 17 kts) - Direct on launch"
    string Summary,
    List<string> HazardsAndNotes
);
