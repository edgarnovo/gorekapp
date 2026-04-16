# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Run locally (Development environment, http://localhost:5280 / https://localhost:7192)
dotnet run --project src/GoRekapp.App/GoRekapp.App.csproj --environment Development

# Build
dotnet build src/GoRekapp.App/GoRekapp.App.csproj

# Publish (Linux x64 self-contained)
dotnet publish src/GoRekapp.App/GoRekapp.App.csproj -c Release -r linux-x64

# OpenAPI explorer (only available in Development)
# Navigate to /openapi/v1.json after running locally
```

There are no automated tests in this project.

## Architecture

**Request flow for a new Strava activity:**

1. Strava POSTs to `POST /api/strava/webhook` (`WebhookController`)
2. Controller calls `IStravaService.UpdateActivityDescriptionAsync(activityId, ownerId)`
3. `StravaService` calls `IOAuthService.GetValidTokenAsync(ownerId)` — this auto-refreshes the token if expired, reading/writing from Azure Table Storage via `ITokenTableStorageRepository`
4. Service fetches the activity from Strava API, checks `HasWeatherInformation()` to skip duplicates
5. Service fetches hourly weather from Open-Meteo Archive API for the activity's GPS location and date
6. `FindClosestHour()` picks the hourly record nearest to `StartDateLocal`
7. Service builds a weather string with emoji, temperature, humidity, wind, and an impact rating, then PUTs it back to Strava

**Dependency injection** is wired in `DependencyInjectionExtensions.cs` (not in `Program.cs`). Three named `HttpClient`s are registered: `StravaClient`, `StravaOAuthClient`, `OpenMeteoClient`. Azure Table Storage uses `ManagedIdentityCredential` — no connection strings.

**Repository pattern**: `TableStorageRepository<T>` is a generic base. `TokenTableStorageRepository` and `ActivityTableStorageRepository` extend it. Tokens use `(ownerId, expiresAt)` as `(PartitionKey, RowKey)`. The activity repository is currently unused (commented out in `StravaService`).

**Configuration** is split by environment (`appsettings.Development.json` / `appsettings.Production.json`). Typed config classes (`StravaConfiguration`, `OpenMeteoConfiguration`) are registered as singletons.

**Frontend** (`wwwroot/`) is a static SPA served by ASP.NET Core's static files middleware. It handles only the OAuth connect flow; all processing is server-side.

## Key constraints

- The `ActivityTableStorageRepository` dependency is injected into `StravaService` but its usage is commented out — do not remove the injection without cleaning up the constructor.
- Weather deduplication relies on string-matching in `HasWeatherInformation()` — adding new weather format strings requires updating that method.
- Open-Meteo is queried with `timezone=auto` and the activity's `StartDateLocal` (not UTC); keep these aligned when modifying the weather fetch.
