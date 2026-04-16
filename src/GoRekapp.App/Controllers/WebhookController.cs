using Microsoft.AspNetCore.Mvc;
using GoRekapp.Configurations;
using GoRekapp.Models.Requests.Strava;
using System.Text.Json;
using GoRekapp.Services.Interfaces;

namespace GoRekapp.Controllers;

[ApiController]
[Route("api/strava/webhook")]
public class WebhookController(IStravaService stravaService, StravaConfiguration stravaConfiguration, ILogger<WebhookController> logger) : ControllerBase
{
	[HttpGet]
	public IActionResult Verify(
		  [FromQuery(Name = "hub.mode")] string hub_mode
		, [FromQuery(Name = "hub.challenge")] string hub_challenge
		, [FromQuery(Name = "hub.verify_token")] string hub_verify_token)
	{
		logger.LogInformation("Received webhook verification request: mode={HubMode}, challenge={HubChallenge}, verify_token={HubVerifyToken}",
			hub_mode, hub_challenge, hub_verify_token);

		if (hub_verify_token == stravaConfiguration.VerifyToken)
		{
			var response = new Dictionary<string, string>
			{
				{ "hub.challenge", hub_challenge }
			};
			return Ok(response);
		}

		return Unauthorized();
	}

	[HttpPost]
	public async Task<IActionResult> Receive([FromBody] WebhookRequest payload)
	{
		logger.LogInformation("Received webhook request: object_type={ObjectType}, aspect_type={AspectType}, owner={Owner}, payload:{Payload}",
			payload.ObjectType, payload.AspectType, payload.OwnerId, JsonSerializer.Serialize(payload));

		if (payload.ObjectType == "activity")
		{
			logger.LogInformation("Processing new activity with ID: {ActivityId}", payload.ObjectId);
			await stravaService.UpdateActivityDescriptionAsync(payload.ObjectId, payload.OwnerId);
		}

		return Ok();
	}
}
