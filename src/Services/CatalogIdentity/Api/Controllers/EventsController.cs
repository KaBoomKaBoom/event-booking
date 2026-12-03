using System.Security.Claims;
using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.CatalogIdentity.Api.Contracts;
using EventBooking.CatalogIdentity.Application.Events.Commands;
using EventBooking.CatalogIdentity.Application.Events.Dtos;
using EventBooking.CatalogIdentity.Application.Events.Queries;
using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.CatalogIdentity.Api.Controllers;

/// <summary>FR-06/FR-07/FR-09/FR-11/FR-12: public catalog browse plus organizer event management.</summary>
[ApiController]
[Route("api/events")]
public sealed class EventsController(
    BrowseEventsHandler browseHandler,
    GetEventDetailHandler detailHandler,
    MyEventsHandler myEventsHandler,
    CreateEventHandler createHandler,
    UpdateEventDraftHandler updateHandler,
    PublishEventHandler publishHandler,
    CancelEventHandler cancelHandler,
    CloneEventHandler cloneHandler,
    ICorrelationIdAccessor correlationIdAccessor) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PagedResult<EventSummaryResponse>>> Browse(
        [FromQuery] string? search, [FromQuery] string? category, [FromQuery] string? city,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var criteria = new EventSearchCriteria(search, category, city, page, Math.Clamp(pageSize, 1, 100));
        var result = await browseHandler.HandleAsync(new BrowseEventsQuery(criteria), cancellationToken);

        var items = result.Items.Select(e => new EventSummaryResponse(
            e.EventId, e.Title, e.Venue, e.City, e.Category, e.StartsAt, e.EndsAt, e.MinPrice, e.MaxPrice, e.Currency)).ToList();

        return Ok(new PagedResult<EventSummaryResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }

    [AllowAnonymous]
    [HttpGet("{eventId:guid}")]
    public async Task<ActionResult<EventDetailResponse>> GetDetail(Guid eventId, CancellationToken cancellationToken)
    {
        var (callerId, callerRole) = TryGetCaller();
        var detail = await detailHandler.HandleAsync(new GetEventDetailQuery(eventId, callerId, callerRole), cancellationToken);

        return Ok(new EventDetailResponse(
            detail.EventId, detail.OwnerId, detail.Status, detail.Title, detail.Description, detail.Venue,
            detail.StartsAt, detail.EndsAt, detail.Category, detail.City, detail.AdmissionMode,
            detail.TicketTypes.Select(t => new TicketTypeResponse(t.TicketTypeId, t.Name, t.Price, t.Currency, t.Quantity, t.SalesStart, t.SalesEnd)).ToList()));
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<MyEventSummaryResponse>>> Mine(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await myEventsHandler.HandleAsync(new MyEventsQuery(GetCallerId(), page, Math.Clamp(pageSize, 1, 100)), cancellationToken);

        var items = result.Items.Select(e => new MyEventSummaryResponse(
            e.EventId, e.Title, e.Status, e.Venue, e.City, e.StartsAt, e.EndsAt)).ToList();

        return Ok(new PagedResult<MyEventSummaryResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpPost]
    public async Task<ActionResult<EventIdResponse>> Create(CreateEventRequest request, CancellationToken cancellationToken)
    {
        var admissionMode = Enum.Parse<AdmissionMode>(request.AdmissionMode, ignoreCase: true);
        var ticketTypes = request.TicketTypes
            .Select(t => new TicketTypeInput(t.Name, t.Price, t.Currency, t.Quantity, t.SalesStart, t.SalesEnd))
            .ToList();

        var result = await createHandler.HandleAsync(
            new CreateEventCommand(GetCallerId(), request.Title, request.Description, request.Venue,
                request.StartsAt, request.EndsAt, request.Category, request.City, admissionMode, ticketTypes),
            cancellationToken);

        return CreatedAtAction(nameof(GetDetail), new { eventId = result.EventId }, new EventIdResponse(result.EventId));
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpPut("{eventId:guid}")]
    public async Task<IActionResult> Update(Guid eventId, UpdateEventRequest request, CancellationToken cancellationToken)
    {
        await updateHandler.HandleAsync(
            new UpdateEventDraftCommand(eventId, GetCallerId(), request.Title, request.Description, request.Venue,
                request.StartsAt, request.EndsAt, request.Category, request.City),
            cancellationToken);

        return NoContent();
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpPost("{eventId:guid}/publish")]
    public async Task<IActionResult> Publish(Guid eventId, CancellationToken cancellationToken)
    {
        await publishHandler.HandleAsync(new PublishEventCommand(eventId, GetCallerId()), cancellationToken);
        return NoContent();
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpPost("{eventId:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid eventId, CancelEventRequest request, CancellationToken cancellationToken)
    {
        await cancelHandler.HandleAsync(
            new CancelEventCommand(eventId, GetCallerId(), request.Reason, correlationIdAccessor.CorrelationId),
            cancellationToken);

        return NoContent();
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName, Roles = nameof(UserRole.Organizer))]
    [HttpPost("{eventId:guid}/clone")]
    public async Task<ActionResult<EventIdResponse>> Clone(Guid eventId, CloneEventRequest request, CancellationToken cancellationToken)
    {
        var result = await cloneHandler.HandleAsync(
            new CloneEventCommand(eventId, GetCallerId(), request.NewStartsAt, request.NewEndsAt),
            cancellationToken);

        return CreatedAtAction(nameof(GetDetail), new { eventId = result.EventId }, new EventIdResponse(result.EventId));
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
