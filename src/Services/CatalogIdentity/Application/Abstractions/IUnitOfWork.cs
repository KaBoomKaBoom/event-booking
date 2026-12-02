namespace EventBooking.CatalogIdentity.Application.Abstractions;

/// <summary>
/// Commits the EF Core change tracker for the current scope. Every command flushes exactly once, after
/// all repository/outbox writes, so the aggregate change and its outbox row commit in one transaction
/// (CLAUDE.md "Catalog and Booking state changes plus their notification outbox rows commit in the same
/// local transaction").
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
