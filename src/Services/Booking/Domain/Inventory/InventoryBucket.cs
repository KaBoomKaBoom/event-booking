using EventBooking.Booking.Domain.Common;

namespace EventBooking.Booking.Domain.Inventory;

/// <summary>
/// General-admission quantity bucket — one row per (EventId, TicketTypeId). Numbered-seat inventory
/// (08-booking-service.md's "one inventory row per numbered seat") is explicitly deferred: the roadmap
/// only requires optional seating after the Must GA vertical slice is reviewed (CLAUDE.md roadmap).
/// Strong consistency comes from EF's optimistic <see cref="Version"/> token plus a unique constraint
/// on (EventId, TicketTypeId); the Application layer retries on a concurrency conflict within one
/// local transaction — never a distributed lock (CLAUDE.md "Booking saga rules").
/// </summary>
public sealed class InventoryBucket
{
    public Guid Id { get; private init; }
    public Guid EventId { get; private init; }
    public Guid TicketTypeId { get; private init; }
    public int TotalQuantity { get; private init; }
    public int HeldQuantity { get; private set; }
    public int SoldQuantity { get; private set; }
    public int Version { get; private set; }

    public int AvailableQuantity => TotalQuantity - HeldQuantity - SoldQuantity;

    private InventoryBucket() { }

    public static InventoryBucket Create(Guid eventId, Guid ticketTypeId, int totalQuantity)
    {
        if (totalQuantity <= 0)
        {
            throw new DomainValidationException("Inventory bucket quantity must be positive.");
        }

        return new InventoryBucket
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            TicketTypeId = ticketTypeId,
            TotalQuantity = totalQuantity,
        };
    }

    /// <summary>Atomically holds <paramref name="quantity"/> units for a reservation. Throws if insufficient availability remains.</summary>
    public void Hold(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainValidationException("Hold quantity must be positive.");
        }

        if (AvailableQuantity < quantity)
        {
            throw new InventoryConflictException($"Only {AvailableQuantity} unit(s) remain for ticket type '{TicketTypeId}'.");
        }

        HeldQuantity += quantity;
        Version++;
    }

    /// <summary>Releases a held quantity back to available — on expiry or payment failure.</summary>
    public void ReleaseHeld(int quantity)
    {
        HeldQuantity = Math.Max(0, HeldQuantity - quantity);
        Version++;
    }

    /// <summary>Moves a held quantity to sold — on successful payment.</summary>
    public void ConfirmHold(int quantity)
    {
        if (HeldQuantity < quantity)
        {
            throw new InvalidStateTransitionException("Cannot confirm more units than are currently held.");
        }

        HeldQuantity -= quantity;
        SoldQuantity += quantity;
        Version++;
    }

    /// <summary>Reverses a sold quantity back to available — on a completed refund/cancellation after issuance.</summary>
    public void ReleaseSold(int quantity)
    {
        SoldQuantity = Math.Max(0, SoldQuantity - quantity);
        Version++;
    }
}
