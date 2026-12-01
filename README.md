# WingCast

WingCast is an ASP.NET Core application for paragliding and hang gliding pilots. It sends a pilot's location and selected flying type to an existing Microsoft Foundry agent, which is responsible for finding sites, checking weather, and returning ranked recommendations.

## How it works

1. The browser sends the location or GPS coordinates and selected flying type to WingCast.
2. WingCast forwards those inputs to the configured Foundry agent.
3. The agent uses its configured tools to resolve the location, discover nearby suitable sites, retrieve current weather, and rank the options.
4. WingCast returns the agent's recommendations to the browser.

WingCast does not independently query geocoding, site, weather, or model APIs. The Foundry agent must have the tools and permissions it needs to perform those tasks. Recommendations are informational and are not certified flight-safety advice.

## Tech stack

- .NET 11
- ASP.NET Core
- Microsoft Foundry Agents
- Microsoft Agent Framework
- Azure Identity (Microsoft Entra ID authentication)
- C#

### Prerequisites

- .NET 11 SDK
- Visual Studio 2022 or later, or Visual Studio Code

### Configure Foundry

Create or select a Microsoft Foundry project and an existing agent. Configure that agent with the tools and access it needs to:

- Resolve place names or coordinates
- Find nearby paragliding or hang gliding sites
- Retrieve current weather for those sites
- Return recommendations as JSON with a `sortedSites` array containing `siteName`, `distanceKm`, `suitabilityScore`, `flightRating`, `windSummary`, `summary`, and `hazardsAndNotes`; when a tool fails, include an `error` message instead of presenting missing data as no sites

WingCast connects to the latest version of the configured agent. The `Microsoft.Agents.AI.Foundry` dependency is currently a prerelease package.

Sign in with an Azure identity that has access to the Foundry project and agent. For local development, install Azure CLI and run `az login`, then set the project endpoint and agent name as user secrets:

```powershell
dotnet user-secrets set "Foundry:ProjectEndpoint" "<your-foundry-project-endpoint>"
dotnet user-secrets set "Foundry:AgentName" "<your-agent-name>"
```

Do not commit project endpoints or credentials to source control. For deployed applications, prefer a managed identity with the required Foundry permissions.

### Run locally

```powershell
dotnet restore
dotnet run
```

The HTTP profile is configured at:

```text
http://localhost:5213
```

The HTTPS profile is also available at:

```text
https://localhost:7018
```

## Key models

- `RankedFlyingSite` describes a site recommendation, including suitability score, flight rating, wind summary, summary, and hazards or notes.
- `FlightRecommendationResponse` contains the ordered list of recommendations returned by the Foundry agent.

## License

This project is licensed under the MIT License. See [LICENSE.txt](LICENSE.txt) for details.
