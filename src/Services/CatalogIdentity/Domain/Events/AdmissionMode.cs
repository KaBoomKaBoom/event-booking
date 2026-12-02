namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>
/// FR-08: Catalog records the organizer's chosen mode; Booking is the authoritative owner of the actual
/// inventory/seat units (CLAUDE.md "Business ownership"). Catalog never decides reservation outcomes.
/// </summary>
public enum AdmissionMode
{
    GeneralAdmission = 0,
    NumberedSeats = 1,
}
