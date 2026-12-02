using EventBooking.Booking.Domain.Common;

namespace EventBooking.Booking.Domain.Bookings;

/// <summary>One requested ticket-type line within a booking; <see cref="UnitPrice"/> is a snapshot taken at reservation time.</summary>
public sealed class BookingItem
{
    public Guid Id { get; private init; }
    public Guid BookingId { get; private set; }
    public Guid TicketTypeId { get; private init; }
    public int Quantity { get; private init; }
    public Money UnitPrice { get; private init; }

    private BookingItem() { }

    public static BookingItem Create(Guid bookingId, Guid ticketTypeId, int quantity, Money unitPrice)
    {
        if (quantity <= 0)
        {
            throw new DomainValidationException("Booking item quantity must be positive.");
        }

        return new BookingItem
        {
            Id = Guid.NewGuid(),
            BookingId = bookingId,
            TicketTypeId = ticketTypeId,
            Quantity = quantity,
            UnitPrice = unitPrice,
        };
    }

    /// <summary>Fixes up the parent reference once the owning <see cref="BookingOrder"/>'s identity is known; called only from <see cref="BookingOrder.CreateReserved"/>.</summary>
    internal void AssignBookingId(Guid bookingId) => BookingId = bookingId;
}
