using System.Text.Json.Serialization;

namespace GoRekapp.Models.Responses.Strava;

public class ActivityResponse
{
	[JsonPropertyName("start_latlng")]
	public List<decimal>? StartLatLng { get; set; }

	[JsonPropertyName("start_date_local")]
	public DateTime? StartDateLocal { get; set; }

	[JsonPropertyName("description")]
	public string? Description { get; set; }
}
