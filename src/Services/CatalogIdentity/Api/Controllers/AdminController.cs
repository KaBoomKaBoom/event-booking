using EventBooking.CatalogIdentity.Api.Contracts;
using EventBooking.CatalogIdentity.Application.Users.Commands;
using EventBooking.CatalogIdentity.Application.Users.Queries;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.CatalogIdentity.Api.Controllers;

/// <summary>
/// FR-05 (partial): organizer approval, plus the email-search lookup an admin uses to find who to
/// approve. Deactivation/reactivation are deferred — see docs/components/catalog-identity-service.md.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Administrator))]
public sealed class AdminController(ApproveOrganizerHandler approveOrganizerHandler, SearchUsersHandler searchUsersHandler) : ControllerBase
{
    [HttpGet("users")]
    public async Task<ActionResult<List<UserSearchResultResponse>>> SearchUsers([FromQuery] string search, CancellationToken cancellationToken)
    {
        var results = await searchUsersHandler.HandleAsync(new SearchUsersQuery(search ?? string.Empty), cancellationToken);

        return Ok(results.Select(u => new UserSearchResultResponse(u.UserId, u.Email, u.DisplayName, u.Role, u.OrganizerApproved)).ToList());
    }

    [HttpPost("users/{userId:guid}/approve-organizer")]
    public async Task<IActionResult> ApproveOrganizer(Guid userId, CancellationToken cancellationToken)
    {
        await approveOrganizerHandler.HandleAsync(new ApproveOrganizerCommand(userId), cancellationToken);
        return NoContent();
    }
}
