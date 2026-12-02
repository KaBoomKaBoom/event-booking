using System.Security.Claims;
using EventBooking.CatalogIdentity.Api.Contracts;
using EventBooking.CatalogIdentity.Application.Festivals.Commands;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.CatalogIdentity.Api.Controllers;

/// <summary>FR-10: organizer-managed festival groupings (Composite pattern).</summary>
[ApiController]
[Route("api/festivals")]
[Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
public sealed class FestivalsController(
    CreateFestivalHandler createHandler,
    AddEventToFestivalHandler addEventHandler) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<FestivalIdResponse>> Create(CreateFestivalRequest request, CancellationToken cancellationToken)
    {
        var result = await createHandler.HandleAsync(new CreateFestivalCommand(GetCallerId(), request.Title), cancellationToken);
        return Ok(new FestivalIdResponse(result.FestivalId));
    }

    [HttpPost("{festivalId:guid}/events")]
    public async Task<IActionResult> AddEvent(Guid festivalId, AddEventToFestivalRequest request, CancellationToken cancellationToken)
    {
        await addEventHandler.HandleAsync(new AddEventToFestivalCommand(festivalId, request.EventId, GetCallerId()), cancellationToken);
        return NoContent();
    }

    private Guid GetCallerId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
