using Azure;
using Azure.AI.OpenAI;
using Microsoft.Extensions.AI;
using WingCast.Services;

var builder = WebApplication.CreateBuilder(args);

// Register HttpClient and WingCastService
builder.Services.AddHttpClient<WingCastService>();

// Register Azure OpenAI via Microsoft.Extensions.AI
var endpoint = builder.Configuration["AzureOpenAI:Endpoint"]!;
var key = builder.Configuration["AzureOpenAI:Key"]!;
var deployment = builder.Configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4o-mini";

builder.Services.AddChatClient(
    new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(key))
        .GetChatClient(deployment)
        .AsIChatClient()
);

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// API Endpoint: /api/sites?location=Flinders&wingType=HangGlider
app.MapGet("/api/sites", async (
    string? location,
    double? lat,
    double? lng,
    string? wingType,
    WingCastService wingCastService,
    CancellationToken ct) =>
{
    try
    {
        string resolvedLocation = "Current Location";

        if (!string.IsNullOrWhiteSpace(location))
        {
            var geo = await wingCastService.GeocodeAsync(location, ct);
            if (geo is null)
                return Results.NotFound(new { error = $"Could not find location '{location}'." });

            lat = geo.Value.Lat;
            lng = geo.Value.Lng;
            resolvedLocation = geo.Value.ResolvedName;
        }

        if (lat is null || lng is null)
            return Results.BadRequest(new { error = "Provide either a location name or coordinates." });

        var selectedWing = string.IsNullOrWhiteSpace(wingType) ? "HangGlider" : wingType;
        var rankedSites = await wingCastService.GetBestSitesAsync(lat.Value, lng.Value, selectedWing, ct);

        return Results.Ok(new { location = resolvedLocation, wingType = selectedWing, sites = rankedSites });
    }
    catch (UpstreamServiceUnavailableException ex)
    {
        app.Logger.LogError(ex, "Upstream provider {Provider} is unavailable", ex.Provider);
        return Results.Problem(
            title: "An external service is unavailable",
            detail: $"{ex.Provider} is currently unavailable. Please try again later.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();
