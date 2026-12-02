using EventBooking.NotificationReporting.Domain.Reporting;

namespace EventBooking.NotificationReporting.Application.Abstractions;

public interface ISalesProjectionRepository
{
    Task<SalesProjection> GetOrCreateAsync(Guid eventId, Guid ticketTypeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesProjection>> ListByEventAsync(Guid eventId, CancellationToken cancellationToken = default);
}

public interface IAttendanceProjectionRepository
{
    Task<AttendanceProjection> GetOrCreateAsync(Guid eventId, Guid ticketTypeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceProjection>> ListByEventAsync(Guid eventId, CancellationToken cancellationToken = default);
}
