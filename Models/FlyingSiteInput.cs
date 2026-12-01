namespace WingCast.Models;

public record FlyingSiteInput(
    string Name,
    double Latitude,
    double Longitude,
    double DistanceKm,
    string IdealWindDirections,
    string SiteNotes,
    double ForecastWindSpeedKnots,
    double ForecastGustsKnots,
    int ForecastWindDirectionDegrees
);
