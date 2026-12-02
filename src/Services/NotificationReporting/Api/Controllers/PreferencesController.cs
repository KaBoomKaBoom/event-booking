using System.Security.Claims;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.NotificationReporting.Api.Contracts;
using EventBooking.NotificationReporting.Application.Preferences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.NotificationReporting.Api.Controllers;

[ApiController]
[Route("api/notifications/preferences")]
[Authorize(AuthenticationSchemes = ForwardedIdentityAuthenticationOptions.SchemeName)]
public sealed class PreferencesController(GetPreferencesHandler getHandler, UpdatePreferencesHandler updateHandler) : ControllerBase
{
    private Guid CallerUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<PreferencesResponse>> GetAsync(CancellationToken cancellationToken)
    {
        var result = await getHandler.HandleAsync(new GetPreferencesQuery(CallerUserId), cancellationToken);
        return Ok(ToResponse(result));
    }

    [HttpPut]
    public async Task<ActionResult<PreferencesResponse>> PutAsync([FromBody] UpdatePreferencesRequest request, CancellationToken cancellationToken)
    {
        var result = await updateHandler.HandleAsync(
            new UpdatePreferencesCommand(CallerUserId, request.SmsEnabled, request.PushEnabled, request.PhoneNumber), cancellationToken);

        return Ok(ToResponse(result));
    }

    private static PreferencesResponse ToResponse(PreferencesDto dto) =>
        new(dto.UserId, dto.EmailAddress, dto.PhoneNumber, dto.EmailEnabled, dto.SmsEnabled, dto.PushEnabled);
}
