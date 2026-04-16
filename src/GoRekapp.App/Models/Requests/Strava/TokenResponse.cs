using System.Text.Json.Serialization;

namespace GoRekapp.Models.Requests.Strava;

public class TokenResponse
{
	[JsonPropertyName("access_token")]
	public string? AccessToken { get; set; }

	[JsonPropertyName("refresh_token")]
	public string? RefreshToken { get; set; }

	[JsonPropertyName("expires_at")]
	public long ExpiresAt { get; set; }

	[JsonPropertyName("athlete")]
	public TokenAthleteResponse? Athlete { get; set; }
}

public class TokenAthleteResponse
{
	[JsonPropertyName("id")]
	public long Id { get; set; }
	[JsonPropertyName("username")]
	public string? Username { get; set; }
}