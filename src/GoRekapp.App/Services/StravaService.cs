using GoRekapp.Models.Constants;
using GoRekapp.Models.Domain;
using GoRekapp.Models.Responses.OpenMeteo;
using GoRekapp.Models.Responses.Strava;
using GoRekapp.Repositories.Interfaces;
using GoRekapp.Services.Interfaces;
using System.Net.Http.Headers;
using System.Text.Json;

namespace GoRekapp.Services;

public class StravaService(IHttpClientFactory httpClientFactory, IOAuthService oAuthService, IActivityTableStorageRepository activityTableStorageRepository, ILogger<StravaService> logger) : IStravaService
{
    private readonly HttpClient _httpClientStrava = httpClientFactory.CreateClient(AppConstants.Clients.StravaClient);
    private readonly HttpClient _httpClientOpenMeteo = httpClientFactory.CreateClient(AppConstants.Clients.OpenMeteoClient);
    private readonly ILogger<StravaService> _logger = logger;

    public async Task UpdateActivityDescriptionAsync(long activityId, long ownerId)
    {
        var token = await oAuthService.GetValidTokenAsync(ownerId);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"activities/{activityId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        var activityResponse = await _httpClientStrava.SendAsync(request);

        if (!activityResponse.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to fetch activity {ActivityId}. Status: {StatusCode}, Content: {Content}",
                activityId, activityResponse.StatusCode, await activityResponse.Content.ReadAsStringAsync());
            return;
        }

        var activityJson = await activityResponse.Content.ReadAsStringAsync();
        _logger.LogDebug("Fetched activity data: {Data}", activityJson);

        //var existsActivity = await activityTableStorageRepository.ExistsAsync((ownerId.ToString(), activityId.ToString()));
        //if (!existsActivity)
        //{
        //    await activityTableStorageRepository.AddAsync(new ActivityTableEntity
        //    {
        //        PartitionKey = ownerId.ToString(),
        //        RowKey = activityId.ToString(),
        //        Activity = activityJson
        //    });
        //}

        var activity = JsonSerializer.Deserialize<ActivityResponse>(activityJson);
        if (activity?.StartLatLng?.Count < 2)
        {
            _logger.LogWarning("Activity {ActivityId} does not have valid start latitude and longitude.", activityId);
            return;
        }

        var lat = activity!.StartLatLng!.FirstOrDefault();
        var lon = activity!.StartLatLng!.LastOrDefault();
        var startDate = activity.StartDateLocal ?? DateTime.Now;
        var existingDescription = activity.Description ?? string.Empty;

        if (HasWeatherInformation(existingDescription))
        {
            _logger.LogInformation("Activity {ActivityId} already has weather information, skipping update", activityId);
            return;
        }

        var weatherText = await GetWeatherTextAsync(lat, lon, startDate, activityId);
        if (weatherText == null)
        {
            _logger.LogWarning("No weather information available for activity {ActivityId} at location ({Latitude}, {Longitude})",
                activityId, lat, lon);
            return;
        }

        var updatedDescription = string.IsNullOrWhiteSpace(existingDescription)
            ? weatherText
            : $"{existingDescription.Trim()}\n\n{weatherText}";

        var updatePayload = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("description", updatedDescription)
        ]);

        using var updateRequest = new HttpRequestMessage(HttpMethod.Put, $"activities/{activityId}")
        {
            Content = updatePayload
        };
        updateRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        var updateResponse = await _httpClientStrava.SendAsync(updateRequest);

        if (!updateResponse.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to update activity {ActivityId}. Status: {StatusCode}, Content: {Content}",
                activityId, updateResponse.StatusCode, await updateResponse.Content.ReadAsStringAsync());
            return;
        }

        _logger.LogInformation("Activity {ActivityId} description updated successfully", activityId);
    }

    private async Task<string?> GetWeatherTextAsync(decimal latitude, decimal longitude, DateTime startDate, long activityId)
    {
        try
        {
            var dateString = startDate.ToString("yyyy-MM-dd");
            var weatherResponse = await _httpClientOpenMeteo.GetAsync($"archive?latitude={latitude}&longitude={longitude}&start_date={dateString}&end_date={dateString}&hourly=temperature_2m,apparent_temperature,weathercode,windspeed_10m,relative_humidity_2m,wind_direction_10m&timezone=auto");

            if (!weatherResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to fetch weather data for activity {ActivityId}. Status: {StatusCode}",
                    activityId, weatherResponse.StatusCode);
                return null;
            }

            var weatherJson = await weatherResponse.Content.ReadAsStringAsync();
            _logger.LogDebug("Fetched weather data for activity {ActivityId}: {Data}", activityId, weatherJson);

            var weather = JsonSerializer.Deserialize<WeatherResponse>(weatherJson);

            if (weather?.Hourly?.Time == null || weather.Hourly.TemperatureTwoMeters == null ||
                weather.Hourly.ApparentTemperature == null || weather.Hourly.WindspeedTenMeters == null || weather.Hourly.WeatherCode == null)
            {
                _logger.LogWarning("Weather data is incomplete for activity {ActivityId}", activityId);
                return null;
            }

            var times = weather.Hourly.Time;
            var temps = weather.Hourly.TemperatureTwoMeters;
            var feelsLike = weather.Hourly.ApparentTemperature;
            var winds = weather.Hourly.WindspeedTenMeters;
            var codes = weather.Hourly.WeatherCode;
            var humidity = weather.Hourly.RelativeHumidityTwoMeters;
            var windDirection = weather.Hourly.WindDirectionTenMeters;

            (decimal temp, decimal feels, decimal wind, int code, int humid, int windDir) = FindClosestHour(startDate, times, temps, feelsLike, winds, codes, humidity, windDirection);

            var weatherImpact = GetWeatherImpact(temp, feels, wind, code, humid);
            var weatherText = $"{WeatherCodeToIcon(code)} {WeatherCodeToText(code)}, {temp:F1}°C (feels like {feels:F1}°C), {humid}% humidity, wind {wind:F1} km/h {WindDirectionToArrow(windDir)}";

            if (!string.IsNullOrEmpty(weatherImpact))
            {
                weatherText += $"\n{weatherImpact}";
            }

            return $"{weatherText}\nvia gorekapp.com";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching weather data for activity {ActivityId} at location ({Latitude}, {Longitude})",
                activityId, latitude, longitude);
            return null;
        }
    }

    private static (decimal Temperature, decimal FeelsLike, decimal Wind, int Code, int Humidity, int WindDirection) FindClosestHour(DateTime startDate, List<DateTime> times, List<decimal> temps, List<decimal> feelsLike, List<decimal> winds, List<int> codes, List<int> humidity, List<int> windDirection)
    {
        var closestIndex = 0;
        var minDiff = double.MaxValue;
        for (int i = 0; i < times.Count; i++)
        {
            var diff = Math.Abs((times[i] - startDate).TotalMinutes);
            if (diff < minDiff)
            {
                minDiff = diff;
                closestIndex = i;
            }
        }

        return (temps[closestIndex], feelsLike[closestIndex], winds[closestIndex], codes[closestIndex], humidity[closestIndex], windDirection[closestIndex]);
    }

    private static string WeatherCodeToText(int code) => code switch
    {
        0 => "Clear sky",
        1 or 2 => "Partly cloudy",
        3 => "Overcast",
        45 or 48 => "Fog",
        51 or 53 or 55 => "Drizzle",
        61 or 63 or 65 => "Rain",
        71 or 73 or 75 => "Snow",
        95 => "Thunderstorm",
        _ => "Unknown"
    };

    private static string WeatherCodeToIcon(int code) => code switch
    {
        0 => "☀️",                 // Clear sky
        1 or 2 => "⛅",            // Partly cloudy
        3 => "☁️",                 // Overcast
        45 or 48 => "🌫️",         // Fog
        51 or 53 or 55 => "🌦️",   // Drizzle
        61 or 63 or 65 => "🌧️",   // Rain
        71 or 73 or 75 => "❄️",   // Snow
        95 => "⛈️",                // Thunderstorm
        _ => "❓"                  // Unknown
    };

    private static string WindDirectionToArrow(int degrees) => degrees switch
    {
        >= 0 and < 23 => "(↑ N)",      // North
        >= 23 and < 68 => "(↗ NE)",    // Northeast
        >= 68 and < 113 => "(→ E)",    // East
        >= 113 and < 158 => "(↘ SE)",  // Southeast
        >= 158 and < 203 => "(↓ S)",   // South
        >= 203 and < 248 => "(↙ SW)",  // Southwest
        >= 248 and < 293 => "(← W)",   // West
        >= 293 and < 338 => "(↖ NW)",  // Northwest
        _ => "(↑ N)"                   // Default to North
    };

    private static string GetWeatherImpact(decimal temperature, decimal feelsLike, decimal windSpeed, int weatherCode, int humidity)
    {
        // Identify the primary weather concern based on thresholds
        var primaryConcern = GetPrimaryWeatherConcern(temperature, feelsLike, windSpeed, weatherCode, humidity);
        
        return !string.IsNullOrEmpty(primaryConcern) ? $"Weather Impact: {primaryConcern}" : string.Empty;
    }

    private static string GetPrimaryWeatherConcern(decimal temperature, decimal feelsLike, decimal windSpeed, int weatherCode, int humidity)
    {
        // Check for dangerous conditions first (highest priority)
        if (weatherCode == 95)
            return "Dangerous - thunderstorm with lightning risk";
        if (windSpeed >= 40)
            return "Dangerous - extreme winds (40+ km/h)";
        if (temperature <= -15 || temperature >= 40)
            return $"Dangerous - extreme temperature ({temperature:F1}°C)";

        // Check for challenging conditions
        if (weatherCode is 61 or 63 or 65)
            return $"Challenging - rain with {windSpeed:F1} km/h winds";
        if (weatherCode is 71 or 73 or 75)
            return $"Challenging - snow at {temperature:F1}°C";
        if (windSpeed >= 25)
            return $"Challenging - strong winds ({windSpeed:F1} km/h)";
        if (temperature <= -5)
            return $"Challenging - very cold ({temperature:F1}°C, feels like {feelsLike:F1}°C)";
        if (temperature >= 32 && humidity > 70)
            return $"Challenging - hot and humid ({temperature:F1}°C, {humidity}% humidity)";

        // Check for moderate concerns
        if (weatherCode is 51 or 53 or 55)
            return "Moderate - light rain, surfaces may be slippery";
        if (weatherCode is 45 or 48)
            return "Moderate - fog reduces visibility";
        if (windSpeed >= 15)
            return $"Moderate - noticeable wind effect ({windSpeed:F1} km/h)";
        if (temperature >= 28)
            return $"Moderate - warm conditions ({temperature:F1}°C), stay hydrated";
        if (temperature <= 2)
            return $"Moderate - cold conditions ({temperature:F1}°C)";

        // Good conditions
        if (temperature >= 15 && temperature <= 25 && windSpeed < 15 && weatherCode <= 2)
            return $"Excellent - ideal conditions ({temperature:F1}°C, light winds)";
        if (temperature >= 10 && temperature <= 28 && weatherCode <= 3)
            return $"Good - comfortable conditions ({temperature:F1}°C)";

        // Default for fair conditions
        return $"Fair - manageable conditions ({temperature:F1}°C)";
    }
    

    private static bool HasWeatherInformation(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return false;

        var weatherIndicators = new[]
        {
            "°C", "°F",
            "wind", "humidity",
            "☀️", "⛅", "☁️", "🌫️", "🌦️", "🌧️", "❄️", "⛈️",
            "Clear sky", "Partly cloudy", "Overcast", "Fog", "Drizzle", "Rain", "Snow", "Thunderstorm",
            "(↑ N)", "(↗ NE)", "(→ E)", "(↘ SE)", "(↓ S)", "(↙ SW)", "(← W)", "(↖ NW)",
            "Weather Impact:", "via gorekapp.com"
        };

        return weatherIndicators.Any(indicator => description.Contains(indicator, StringComparison.OrdinalIgnoreCase));
    }
}
