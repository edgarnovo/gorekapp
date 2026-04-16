using System.Text.Json.Serialization;

namespace GoRekapp.Models.Responses.OpenMeteo;

public class WeatherResponse
{
	[JsonPropertyName("hourly")]
	public HourlyData? Hourly { get; set; }
}

public class HourlyData
{
	[JsonPropertyName("time")]
	public List<DateTime>? Time { get; set; }

	[JsonPropertyName("temperature_2m")]
	public List<decimal>? TemperatureTwoMeters { get; set; }

	[JsonPropertyName("apparent_temperature")]
	public List<decimal>? ApparentTemperature { get; set; }

	[JsonPropertyName("windspeed_10m")]
	public List<decimal>? WindspeedTenMeters { get; set; }

	[JsonPropertyName("weathercode")]
	public List<int>? WeatherCode { get; set; }

	[JsonPropertyName("relative_humidity_2m")]
	public List<int>? RelativeHumidityTwoMeters { get; set; }

	[JsonPropertyName("wind_direction_10m")]
	public List<int>? WindDirectionTenMeters { get; set; }
}