using Microsoft.Extensions.AI;
using System.Globalization;
using System.Text.Json;
using WingCast.Models;

namespace WingCast.Services;

public class WingCastService(HttpClient http, IChatClient chatClient)
{
    public async Task<(double Lat, double Lng, string ResolvedName)?> GeocodeAsync(string locationQuery, CancellationToken ct = default)
    {
        var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(locationQuery)}&count=1&format=json";

        string json;
        try
        {
            json = await http.GetStringAsync(url, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new UpstreamServiceUnavailableException("Open-Meteo geocoding", ex);
        }
        using var doc = JsonDocument.Parse(json);

        if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
            return null;

        var first = results[0];
        var lat = first.GetProperty("latitude").GetDouble();
        var lng = first.GetProperty("longitude").GetDouble();
        var name = first.GetProperty("name").GetString() ?? locationQuery;
        var country = first.TryGetProperty("country", out var c) ? c.GetString() : "";

        return (lat, lng, $"{name}, {country}".Trim(',', ' '));
    }

    public async Task<List<RankedFlyingSite>> GetBestSitesAsync(
        double lat,
        double lng,
        string wingType = "HangGlider",
        CancellationToken ct = default)
    {
        // 1. Fetch sites within 80km from ParaglidingEarth
        var latValue = lat.ToString(CultureInfo.InvariantCulture);
        var lngValue = lng.ToString(CultureInfo.InvariantCulture);
        var pgeUrl = $"https://paraglidingearth.com/api.php?lat={latValue}&lng={lngValue}&distance=80&limit=10&style=detailled";

        string pgeJson;
        try
        {
            pgeJson = await http.GetStringAsync(pgeUrl, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new UpstreamServiceUnavailableException("ParaglidingEarth site data", ex);
        }
        using var pgeDoc = JsonDocument.Parse(pgeJson);

        if (!pgeDoc.RootElement.TryGetProperty("sites", out var sitesElement))
            return [];

        var siteInputs = new List<FlyingSiteInput>();
        var isParaglider = wingType.Equals("Paraglider", StringComparison.OrdinalIgnoreCase);

        foreach (var site in sitesElement.EnumerateArray())
        {
            // Filter based on selected discipline (hanggliding vs paragliding flag)
            var disciplineKey = isParaglider ? "paragliding" : "hanggliding";
            var flag = site.TryGetProperty(disciplineKey, out var prop) ? prop.GetString() : "1";
            if (flag == "0") continue;

            var name = site.GetProperty("name").GetString() ?? "Unknown Site";
            var siteLat = double.Parse(site.GetProperty("lat").GetString() ?? "0");
            var siteLng = double.Parse(site.GetProperty("lng").GetString() ?? "0");
            var distance = site.TryGetProperty("distance", out var d) ? double.Parse(d.GetString() ?? "0") : 0;
            var notes = site.TryGetProperty("comments", out var c) ? c.GetString() ?? "" : "";

            // Extract ideal wind directions
            string[] dirs = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
            var goodDirs = dirs.Where(dir => site.TryGetProperty(dir, out var val) && (val.GetString() == "2" || val.GetString() == "1")).ToList();
            var idealWinds = goodDirs.Count > 0 ? string.Join(", ", goodDirs) : "Not specified in database";

            // 2. Fetch live wind in knots from Open-Meteo
            var siteLatValue = siteLat.ToString(CultureInfo.InvariantCulture);
            var siteLngValue = siteLng.ToString(CultureInfo.InvariantCulture);
            var weatherUrl = $"https://api.open-meteo.com/v1/forecast?latitude={siteLatValue}&longitude={siteLngValue}&current=wind_speed_10m,wind_direction_10m,wind_gusts_10m&wind_speed_unit=kn";

            string weatherJson;
            try
            {
                weatherJson = await http.GetStringAsync(weatherUrl, ct);
            }
            catch (HttpRequestException ex)
            {
                throw new UpstreamServiceUnavailableException("Open-Meteo weather", ex);
            }
            using var weatherDoc = JsonDocument.Parse(weatherJson);
            var current = weatherDoc.RootElement.GetProperty("current");

            var windSpeed = current.GetProperty("wind_speed_10m").GetDouble();
            var windGusts = current.GetProperty("wind_gusts_10m").GetDouble();
            var windDir = current.GetProperty("wind_direction_10m").GetInt32();

            siteInputs.Add(new FlyingSiteInput(
                name, siteLat, siteLng, distance, idealWinds,
                notes.Length > 400 ? notes[..400] : notes,
                windSpeed, windGusts, windDir
            ));
        }

        if (siteInputs.Count == 0) return [];

        // 3. Tailor AI wind thresholds to Hang Glider vs Paraglider
        var windGuidelines = isParaglider
            ? "Ideal paragliding wind speed is 5-13 knots. Wind > 16 knots or gust spread > 6 knots is hazardous (blowout/collapse risk) and must drop the score sharply."
            : "Ideal hang gliding wind speed is 8-18 knots. Wind > 22 knots or gust spread > 8 knots is hazardous and must drop the score sharply.";

        var payload = JsonSerializer.Serialize(siteInputs);
        var prompt = $"""
            You are WingCast AI, an expert free-flight safety officer and meteorologist evaluating sites for a {wingType}.
            Analyze these flying sites and their current live weather conditions.

            Scoring Rules (0-100):
            - Convert ForecastWindDirectionDegrees (0=N, 90=E, 180=S, 270=W) and compare it to IdealWindDirections.
            - Direct alignment = high score (80-100). Slight cross (<30 deg) = moderate (50-79). Crosswind (>45 deg) or tailwind = low (<30).
            - {windGuidelines}
            - Summarize the wind clearly in WindSummary (e.g., "12 kts SSW, Gusts 15 kts").
            - Include key site details and any weather/launch hazards in HazardsAndNotes.
            - Sort the output list from highest SuitabilityScore to lowest.

            Data:
            {payload}
            """;

        var response = await chatClient.GetResponseAsync<FlightRecommendationResponse>(prompt, cancellationToken: ct);
        return response.TryGetResult(out var result)
            ? result.SortedSites.OrderByDescending(s => s.SuitabilityScore).ToList()
            : [];
    }
}
