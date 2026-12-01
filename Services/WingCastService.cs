using Microsoft.Agents.AI;
using System.Text.Json;
using WingCast.Models;

namespace WingCast.Services;

public class WingCastService(AIAgent agent)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<FlightRecommendationResponse> GetRecommendationsAsync(
        string? location,
        double? latitude,
        double? longitude,
        string wingType,
        CancellationToken ct = default)
    {
        var input = JsonSerializer.Serialize(new
        {
            Location = location,
            Latitude = latitude,
            Longitude = longitude,
            WingType = wingType
        }, JsonOptions);

        var prompt = $"""
            Handle the complete WingCast request using your configured tools and knowledge. Resolve the location if a place name was provided, find nearby sites suitable for the requested flying type, retrieve current weather for those sites, and rank the sites for the requested discipline.

            Do not rely on WingCast to perform geocoding, site discovery, or weather retrieval. Use your configured tools for those tasks. Never invent locations, sites, forecasts, or observations. If required information cannot be obtained, return an empty sortedSites array and explain the failure in the error field.

            Return only a JSON object with a sortedSites array and an optional error string. Each site must have siteName, distanceKm, suitabilityScore, flightRating, windSummary, summary, and hazardsAndNotes fields. Sort sites by suitabilityScore descending. Use an empty sortedSites array without an error only when the tools confirm there are no suitable sites.

            User input:
            {input}
            """;

        var response = await agent.RunAsync(prompt, cancellationToken: ct);
        if (string.IsNullOrWhiteSpace(response.Text))
            throw new InvalidAgentResponseException("The Foundry agent returned an empty response.");

        try
        {
            var recommendations = JsonSerializer.Deserialize<FlightRecommendationResponse>(response.Text, JsonOptions);
            if (recommendations?.SortedSites is null)
                throw new InvalidAgentResponseException("The Foundry agent response is missing the sortedSites array.");

            return recommendations;
        }
        catch (JsonException ex)
        {
            throw new InvalidAgentResponseException("The Foundry agent response was not valid WingCast JSON.", ex);
        }
    }
}
