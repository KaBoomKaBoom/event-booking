using System.Security.Claims;
using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Api.Contracts;
using EventBooking.CatalogIdentity.Application.Festivals.Commands;
using EventBooking.CatalogIdentity.Application.Festivals.Queries;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.CatalogIdentity.Api.Controllers;

/// <summary>FR-10: public festival browse/detail plus organizer-managed festival groupings (Composite pattern).</summary>
[ApiController]
[Route("api/festivals")]
public sealed class FestivalsController(
    CreateFestivalHandler createHandler,
    AddEventToFestivalHandler addEventHandler,
    BrowseFestivalsHandler browseHandler,
    GetFestivalDetailHandler detailHandler,
    MyFestivalsHandler myFestivalsHandler) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PagedResult<FestivalSummaryResponse>>> Browse(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await browseHandler.HandleAsync(new BrowseFestivalsQuery(page, Math.Clamp(pageSize, 1, 100)), cancellationToken);

        var items = result.Items.Select(f => new FestivalSummaryResponse(
            f.FestivalId, f.Title, f.Status, f.StartsAt, f.EndsAt, f.MinPrice, f.MaxPrice, f.Currency, f.EventCount)).ToList();

        return Ok(new PagedResult<FestivalSummaryResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }

    [AllowAnonymous]
    [HttpGet("{festivalId:guid}")]
    public async Task<ActionResult<FestivalDetailResponse>> GetDetail(Guid festivalId, CancellationToken cancellationToken)
    {
        var (callerId, callerRole) = TryGetCaller();
        var detail = await detailHandler.HandleAsync(new GetFestivalDetailQuery(festivalId, callerId, callerRole), cancellationToken);

        return Ok(new FestivalDetailResponse(
            detail.FestivalId, detail.OwnerId, detail.Title, detail.Status, detail.StartsAt, detail.EndsAt,
            detail.MinPrice, detail.MaxPrice, detail.Currency,
            detail.Events.Select(e => new FestivalEventSummaryResponse(
                e.EventId, e.Title, e.Venue, e.City, e.Status, e.StartsAt, e.EndsAt, e.MinPrice, e.MaxPrice, e.Currency)).ToList()));
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<FestivalSummaryResponse>>> Mine(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await myFestivalsHandler.HandleAsync(new MyFestivalsQuery(GetCallerId(), page, Math.Clamp(pageSize, 1, 100)), cancellationToken);

        var items = result.Items.Select(f => new FestivalSummaryResponse(
            f.FestivalId, f.Title, f.Status, f.StartsAt, f.EndsAt, f.MinPrice, f.MaxPrice, f.Currency, f.EventCount)).ToList();

        return Ok(new PagedResult<FestivalSummaryResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpPost]
    public async Task<ActionResult<FestivalIdResponse>> Create(CreateFestivalRequest request, CancellationToken cancellationToken)
    {
        var result = await createHandler.HandleAsync(new CreateFestivalCommand(GetCallerId(), request.Title), cancellationToken);
        return Ok(new FestivalIdResponse(result.FestivalId));
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpPost("{festivalId:guid}/events")]
    public async Task<IActionResult> AddEvent(Guid festivalId, AddEventToFestivalRequest request, CancellationToken cancellationToken)
    {
        await addEventHandler.HandleAsync(new AddEventToFestivalCommand(festivalId, request.EventId, GetCallerId()), cancellationToken);
        return NoContent();
    }

    private Guid GetCallerId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private (Guid? CallerId, UserRole? CallerRole) TryGetCaller()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var roleClaim = User.FindFirstValue(ClaimTypes.Role);
        if (idClaim is null || !Guid.TryParse(idClaim, out var id))
        {
            return (null, null);
        }

        return (id, roleClaim is null ? null : Enum.Parse<UserRole>(roleClaim));
    }
}
