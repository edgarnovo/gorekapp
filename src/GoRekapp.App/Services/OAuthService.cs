
using System.Text.Json;
using GoRekapp.Configurations;
using GoRekapp.Models.Constants;
using GoRekapp.Models.Domain;
using GoRekapp.Models.Exceptions;
using GoRekapp.Models.Requests.Strava;
using GoRekapp.Repositories.Interfaces;
using GoRekapp.Services.Interfaces;

namespace GoRekapp.Services;

public class OAuthService(IHttpClientFactory httpClientFactory, StravaConfiguration stravaConfiguration, ITokenTableStorageRepository tokenTableStorageRepository, ILogger<OAuthService> logger) : IOAuthService
{
	private readonly HttpClient _httpClientStravaOAuth = httpClientFactory.CreateClient(AppConstants.Clients.StravaOAuthClient);

	public async Task<string> RequestTokenAsync(string authCode, string scope)
	{
		// Validate permissions
		if (!HasRequiredPermissions(scope))
		{
			logger.LogWarning("Granted insufficient permissions. Granted: {GrantedScope}", scope);

			throw new GoRekappException(
				GoRekappErrorCode.InsufficientPermissions,
				$"Granted insufficient permissions: {scope}",
				new Dictionary<string, object>
				{
					{ "GrantedScope", scope ?? "none" },
					{ "RequiredScope", "activity:read,activity:read_all,activity:write" }
				}
			);
		}

		var form = new FormUrlEncodedContent(new Dictionary<string, string>
		{
			{ "client_id", stravaConfiguration.ClientId! },
			{ "client_secret", stravaConfiguration.ClientSecret! },
			{ "code", authCode! },
			{ "grant_type", "authorization_code" }
		});

		var tokenResponse = await _httpClientStravaOAuth.PostAsync("token", form);
		var tokenJson = await tokenResponse.Content.ReadAsStringAsync();

		var token = JsonSerializer.Deserialize<TokenResponse>(tokenJson);

		if (token is null
			|| token.Athlete is null)
		{
			throw new GoRekappException(
				GoRekappErrorCode.AuthenticationFailed,
				"Failed to deserialize token response or athlete information is missing.",
				new Dictionary<string, object> { { "TokenJson", tokenJson } }
			);
		}

		await tokenTableStorageRepository.AddAsync(new TokenTableEntity
		{
			PartitionKey = token.Athlete.Id.ToString(),
			RowKey = token.ExpiresAt.ToString(),
			AccessToken = token.AccessToken!,
			RefreshToken = token.RefreshToken!
		});

		return tokenJson;
	}

	public async Task<TokenTableEntity> RefreshTokenAsync(TokenTableEntity expiredToken)
	{
		var form = new FormUrlEncodedContent(new Dictionary<string, string>
		{
			{ "client_id", stravaConfiguration.ClientId! },
			{ "client_secret", stravaConfiguration.ClientSecret! },
			{ "refresh_token", expiredToken.RefreshToken },
			{ "grant_type", "refresh_token" }
		});

		var response = await _httpClientStravaOAuth.PostAsync("token", form);
		response.EnsureSuccessStatusCode();

		var tokenJson = await response.Content.ReadAsStringAsync();
		var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(tokenJson);

		if (tokenResponse?.AccessToken == null || tokenResponse.RefreshToken == null)
		{
			throw new InvalidOperationException("Failed to refresh token: Invalid response from Strava");
		}

		var newToken = new TokenTableEntity
		{
			PartitionKey = expiredToken.PartitionKey,
			RowKey = tokenResponse.ExpiresAt.ToString(),
			AccessToken = tokenResponse.AccessToken,
			RefreshToken = tokenResponse.RefreshToken
		};

		await tokenTableStorageRepository.AddAsync(newToken);

		logger.LogInformation("Token refreshed successfully for owner ID {OwnerId}", expiredToken.PartitionKey);

		_ = Task.Run(async () =>
		{
			try
			{
				await CleanupExpiredTokensAsync(long.Parse(expiredToken.PartitionKey));
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Failed to cleanup expired tokens for owner {OwnerId}", expiredToken.PartitionKey);
			}
		});

		return newToken;
	}

	public async Task<TokenTableEntity> GetValidTokenAsync(long ownerId)
	{
		var tokens = await tokenTableStorageRepository.QueryAsync($"PartitionKey eq '{ownerId}'");
		var token = tokens.OrderByDescending(t => long.Parse(t.RowKey)).FirstOrDefault();

		if (token == null)
		{
			throw new GoRekappException(
				GoRekappErrorCode.TokenNotFound,
				$"No access token found for owner ID {ownerId}",
				new Dictionary<string, object> { { "OwnerId", ownerId } }
			);
		}

		if (IsTokenExpired(long.Parse(token.RowKey)))
		{
			return await RefreshTokenAsync(token);
		}

		return token;
	}

	private static bool IsTokenExpired(long expiresAt)
	{
		var expirationTime = DateTimeOffset.FromUnixTimeSeconds(expiresAt);
		return DateTimeOffset.UtcNow >= expirationTime.AddMinutes(-5);
	}

	public async Task CleanupExpiredTokensAsync(long ownerId)
	{
		var tokens = await tokenTableStorageRepository.QueryAsync($"PartitionKey eq '{ownerId}'");
		var expiredTokens = tokens.Where(t => IsTokenExpired(long.Parse(t.RowKey))).ToList();

		foreach (var expiredToken in expiredTokens)
		{
			try
			{
				await tokenTableStorageRepository.DeleteAsync((expiredToken.PartitionKey, expiredToken.RowKey));
				logger.LogInformation("Deleted expired token for owner {OwnerId}, expires at {ExpiresAt}",
					ownerId, expiredToken.RowKey);
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Failed to delete expired token for owner {OwnerId}, row key {RowKey}",
					ownerId, expiredToken.RowKey);
			}
		}
	}

	private static bool HasRequiredPermissions(string? grantedScope)
	{
		if (string.IsNullOrEmpty(grantedScope))
			return false;

		var requiredPermissions = new[] { "activity:read", "activity:read_all", "activity:write" };
		var grantedPermissions = grantedScope.Split(',', StringSplitOptions.RemoveEmptyEntries)
										   .Select(s => s.Trim())
										   .ToHashSet();

		return requiredPermissions.All(grantedPermissions.Contains);
	}
}
