# GoRekapp

![GoRekapp](assets/gorekapp.png)

A weather intelligence service for Strava athletes. GoRekapp automatically enriches your activity descriptions with detailed weather conditions — temperature, wind, humidity, and a performance impact assessment — fetched from historical weather data at the exact time and location of your run.

## How It Works

1. Connect your Strava account via OAuth2
2. Strava sends a webhook event when you record an activity
3. GoRekapp fetches the activity's GPS location and start time
4. Historical weather data is retrieved from Open-Meteo for that exact moment
5. Your activity description is automatically updated with weather details and an impact rating (Excellent / Good / Moderate / Challenging / Dangerous)

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | C# / ASP.NET Core 9.0 |
| Cloud Storage | Azure Table Storage (Managed Identity) |
| Weather API | [Open-Meteo Archive API](https://open-meteo.com) |
| Activity API | [Strava API v3](https://developers.strava.com) |
| Frontend | Vanilla HTML/CSS/JS (SPA in `wwwroot/`) |

## Project Structure

```
gorekapp/
├── assets/               # Images and static assets
├── src/
│   └── GoRekapp.App/
│       ├── Controllers/          # API endpoints (Auth, Webhook)
│       ├── Services/             # Business logic (Strava, OAuth)
│       ├── Repositories/         # Azure Table Storage access
│       ├── Models/
│       │   ├── Constants/        # App-wide constants
│       │   ├── Domain/           # Entity models
│       │   ├── Exceptions/       # Custom exceptions with error codes
│       │   ├── Requests/         # Incoming request DTOs
│       │   └── Responses/        # API response DTOs
│       ├── Configurations/       # Typed config classes
│       ├── wwwroot/              # Static frontend (index.html, app.js, styles.css)
│       └── GoRekapp.App.csproj
└── GoRekapp.slnx
```

## Getting Started

### Prerequisites

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- Azure Storage account (or Azurite for local dev)
- Strava developer app (Client ID + Secret)

### Configuration

The app uses environment-specific `appsettings.{Environment}.json` files. Key sections:

```json
{
  "Strava": {
    "ClientId": "",
    "ClientSecret": "",
    "RedirectUri": "https://your-domain/api/strava/auth/callback",
    "VerifyToken": ""
  },
  "OpenMeteo": {
    "BaseUrl": "https://archive-api.open-meteo.com/v1/"
  },
  "TableStorage": {
    "Uri": "https://your-storage.table.core.windows.net"
  }
}
```

Authentication to Azure Table Storage uses **Managed Identity** — no connection strings needed in production.

### Running Locally

```bash
# Restore dependencies
dotnet restore src/GoRekapp.App/GoRekapp.App.csproj

# Run in Development mode
dotnet run --project src/GoRekapp.App/GoRekapp.App.csproj --environment Development

# HTTPS: https://localhost:7192
# HTTP:  http://localhost:5280
```

### Building

```bash
# Debug build
dotnet build src/GoRekapp.App/GoRekapp.App.csproj

# Production publish (Linux x64, self-contained)
dotnet publish src/GoRekapp.App/GoRekapp.App.csproj -c Release -r linux-x64
```

## API Endpoints

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/strava/auth/start` | Initiates Strava OAuth2 flow |
| `GET` | `/api/strava/auth/callback` | Handles OAuth callback, stores tokens |
| `GET` | `/api/strava/webhook` | Webhook verification handshake |
| `POST` | `/api/strava/webhook` | Processes activity events and triggers enrichment |

## Weather Impact Rating

| Rating | Conditions |
|---|---|
| Excellent | Ideal conditions |
| Good | Minor discomfort |
| Moderate | Noticeable impact |
| Challenging | Rain, strong wind, heat/cold |
| Dangerous | Extreme conditions |

## Error Codes

| Range | Category |
|---|---|
| 1001–1004 | Authentication |
| 2001–2003 | External API |
| 3001–3003 | Data |
| 4001 | Database |
| 9999 | Unknown |

## Live App

[gorekapp.com](https://gorekapp.com)
