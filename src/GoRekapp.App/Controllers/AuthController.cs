using Microsoft.AspNetCore.Mvc;
using GoRekapp.Configurations;
using GoRekapp.Models.Exceptions;
using GoRekapp.Services.Interfaces;

namespace GoRekapp.Controllers;

[ApiController]
[Route("api/strava/auth")]
public class AuthController(StravaConfiguration stravaConfiguration, IOAuthService oAuthService, ILogger<AuthController> logger) : ControllerBase
{
	[HttpGet("start")]
	public IActionResult Start()
	{
		logger.LogInformation("Starting Strava OAuth2 authorization process.");

		var redirectUrl =
		   $"{stravaConfiguration.BaseUrl}oauth/authorize?client_id={stravaConfiguration.ClientId}" +
		   $"&response_type=code&redirect_uri={Uri.EscapeDataString(stravaConfiguration.RedirectUri!)}" +
		   $"&scope=activity:read,activity:read_all,activity:write" +
		   $"&approval_prompt=force";

		return Redirect(redirectUrl);
	}

	[HttpGet("callback")]
	public async Task<IActionResult> CallbackAsync([FromQuery] string code, [FromQuery] string scope)
	{
		if (string.IsNullOrEmpty(code))
		{
			return BadRequest("Authorization code is missing.");
		}

		try
		{
			await oAuthService.RequestTokenAsync(code, scope);
			return Redirect("/?success=true");
		}
		catch (GoRekappException ex)
		{
			logger.LogWarning(ex, "OAuth error {ErrorCode}: {Message}", ex.ErrorCode, ex.Message);
			return Redirect($"/?error={ex.ErrorCode:D}");
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Unexpected error during OAuth callback processing");
			return Redirect($"/?error={GoRekappErrorCode.UnknownError:D}");
		}
	}
}
