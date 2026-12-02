using EventBooking.CatalogIdentity.Application.Users.Commands;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.CatalogIdentity.Api.Controllers;

/// <summary>
/// FR-05 (partial): only organizer approval is implemented in this slice. Deactivation/reactivation and
/// a browsable pending-organizer-requests list are deferred — see docs/components/catalog-identity-service.md.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Administrator))]
public sealed class AdminController(ApproveOrganizerHandler approveOrganizerHandler) : ControllerBase
{
    [HttpPost("users/{userId:guid}/approve-organizer")]
    public async Task<IActionResult> ApproveOrganizer(Guid userId, CancellationToken cancellationToken)
    {
        await approveOrganizerHandler.HandleAsync(new ApproveOrganizerCommand(userId), cancellationToken);
        return NoContent();
    }
}
