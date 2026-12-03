using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Common;
using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Events.Commands;

public sealed class CreateEventHandler(
    IUserRepository userRepository,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<CreateEventResult> HandleAsync(CreateEventCommand command, CancellationToken cancellationToken)
    {
        var owner = await userRepository.GetByIdAsync(command.OwnerId, cancellationToken)
            ?? throw new ForbiddenException("Only an approved organizer can create events.");

        // Service-level recheck: the gateway/controller role claim is not authoritative on its own
        // (CLAUDE.md "Gateway authentication does not replace service-level authorization").
        if (!owner.IsActive() || owner.Role != UserRole.Organizer || !owner.OrganizerApproved)
        {
            throw new ForbiddenException("Only an approved organizer can create events.");
        }

        // Booking (the authoritative inventory owner, CLAUDE.md "Business ownership") only implements
        // general-admission InventoryBucket quantities - numbered-seat inventory is explicitly deferred
        // per the roadmap ("Implement optional seating... only after the Must vertical slice"). Rejecting
        // NumberedSeats here prevents creating an event whose admission mode implies a capability
        // (seat-level inventory/assignment) that silently never actually applies at booking time.
        if (command.AdmissionMode == AdmissionMode.NumberedSeats)
        {
            throw new ValidationFailedException("Numbered-seat admission is not yet supported; create this event as General admission.");
        }

        var now = clock.UtcNow;
        var builder = new EventBuilder()
            .ForOwner(owner.Id)
            .WithTitle(command.Title)
            .WithDescription(command.Description)
            .WithVenue(command.Venue)
            .WithSchedule(command.StartsAt, command.EndsAt)
            .WithCategory(command.Category)
            .WithCity(command.City)
            .WithAdmissionMode(command.AdmissionMode);

        foreach (var ticketType in command.TicketTypes)
        {
            builder.AddTicketType(
                ticketType.Name,
                new Money(ticketType.PriceAmount, ticketType.Currency),
                ticketType.Quantity,
                ticketType.SalesStart,
                ticketType.SalesEnd);
        }

        var @event = builder.Build(now);

        await eventRepository.AddAsync(@event, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateEventResult(@event.Id);
    }
}
