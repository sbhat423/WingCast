# WingCast

WingCast is an ASP.NET Core web application under development for ranking hang gliding sites based on forecast conditions and site-specific flying information.

## Overview

The project is intended to help hang gliding pilots compare available flying locations using:

- Distance from the hang gliding pilot's location
- Forecast wind speed and gusts
- Forecast wind direction
- Ideal wind directions for each site
- Site notes and hazards

The application currently uses a minimal ASP.NET Core setup and defines data models for hang gliding site inputs and ranked recommendations.

## Tech stack

- .NET 11
- ASP.NET Core
- Azure AI OpenAI
- Microsoft.Extensions.AI
- C#

### Prerequisites

- .NET 11 SDK
- Visual Studio 2022 or later, or Visual Studio Code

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

- `FlyingSiteInput` describes a hang gliding site and its forecast conditions.
- `RankedFlyingSite` contains a suitability score, flight rating, wind summary, summary, and hazards or notes.
- `FlightRecommendationResponse` contains the ordered list of ranked hang gliding sites.

## License

This project is licensed under the MIT License. See [LICENSE.txt](LICENSE.txt) for details.
