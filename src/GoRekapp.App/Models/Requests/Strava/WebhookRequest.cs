using System.Text.Json.Serialization;

namespace GoRekapp.Models.Requests.Strava;

public class WebhookRequest
{
	[JsonPropertyName("object_type")]
	public string ObjectType { get; set; } = "";

	[JsonPropertyName("aspect_type")]
	public string AspectType { get; set; } = "";

	[JsonPropertyName("object_id")]
	public long ObjectId { get; set; }

	[JsonPropertyName("owner_id")]
	public long OwnerId { get; set; }
}
