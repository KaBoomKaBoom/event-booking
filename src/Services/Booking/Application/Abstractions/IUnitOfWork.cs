namespace EventBooking.Booking.Application.Abstractions;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards all tracked entities so a bounded retry after a <see cref="ConcurrencyConflictException"/>
    /// re-reads fresh rows (and their current optimistic-concurrency version) instead of EF's identity
    /// resolution silently handing back the same now-stale tracked instances from the failed attempt.
    /// </summary>
    void ClearTracking();
}
