namespace EventBooking.CatalogIdentity.Application.Users.Commands;

/// <summary>FR-05 (partial): an Administrator promotes an Attendee to an approved Organizer.</summary>
public sealed record ApproveOrganizerCommand(Guid UserId);
