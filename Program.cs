using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry;
using System.Text.Json;
using WingCast.Models;
using WingCast.Services;

var builder = WebApplication.CreateBuilder(args);

var projectEndpoint = builder.Configuration["Foundry:ProjectEndpoint"]
    ?? throw new InvalidOperationException("Configure Foundry:ProjectEndpoint with your Microsoft Foundry project endpoint.");
var agentName = builder.Configuration["Foundry:AgentName"]
    ?? throw new InvalidOperationException("Configure Foundry:AgentName with the name of your existing Microsoft Foundry agent.");

var projectClient = new AIProjectClient(new Uri(projectEndpoint), new DefaultAzureCredential());
var agentRecord = await projectClient.AgentAdministrationClient.GetAgentAsync(agentName);
AIAgent agent = projectClient.AsAIAgent(agentRecord);
builder.Services.AddSingleton(agent);
builder.Services.AddSingleton<WingCastService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/sites", async (
    string? location,
    double? lat,
    double? lng,
    string? wingType,
    WingCastService wingCastService,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(location) && (lat is null || lng is null))
        return Results.BadRequest(new { error = "Provide either a location name or both latitude and longitude coordinates." });

    if (!string.IsNullOrWhiteSpace(location) && (lat is not null || lng is not null))
        return Results.BadRequest(new { error = "Provide a location name or coordinates, not both." });

    var selectedWing = string.IsNullOrWhiteSpace(wingType) ? "HangGlider" : wingType;
    if (!selectedWing.Equals("HangGlider", StringComparison.OrdinalIgnoreCase)
        && !selectedWing.Equals("Paraglider", StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest(new { error = "wingType must be HangGlider or Paraglider." });

    try
    {
        var recommendations = await wingCastService.GetRecommendationsAsync(location, lat, lng, selectedWing, ct);
        if (!string.IsNullOrWhiteSpace(recommendations.Error))
        {
            app.Logger.LogWarning("Microsoft Foundry agent could not complete a request: {AgentError}", recommendations.Error);
            return Results.Problem(
                title: "Microsoft Foundry agent could not complete the request",
                detail: recommendations.Error,
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var displayLocation = location ?? (lat is not null && lng is not null ? "Current Location" : "Unknown Location");
        return Results.Ok(new { location = displayLocation, wingType = selectedWing, sites = recommendations.SortedSites });
    }
    catch (Azure.RequestFailedException ex)
    {
        app.Logger.LogError(ex, "Microsoft Foundry agent request failed with status {Status}", ex.Status);
        var statusCode = ex.Status == 429 || ex.Status >= 500
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status502BadGateway;
        return Results.Problem(
            title: "Microsoft Foundry agent request failed",
            detail: "The configured Foundry agent could not complete the request. Check the service status, agent configuration, and app identity permissions.",
            statusCode: statusCode);
    }
    catch (InvalidAgentResponseException ex)
    {
        app.Logger.LogError(ex, "Microsoft Foundry agent returned an invalid recommendation response");
        return Results.Problem(
            title: "Invalid response from Microsoft Foundry agent",
            detail: "The agent response did not match WingCast's expected recommendation format. Configure the agent to return the required JSON structure.",
            statusCode: StatusCodes.Status502BadGateway);
    }
});

app.Run();
