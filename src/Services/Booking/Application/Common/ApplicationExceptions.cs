namespace EventBooking.Booking.Application.Common;

public abstract class BookingApplicationException(string message) : Exception(message);

public sealed class ValidationFailedException(string message) : BookingApplicationException(message);

public sealed class ResourceNotFoundException(string message) : BookingApplicationException(message);

public sealed class ForbiddenException(string message) : BookingApplicationException(message);

public sealed class ConflictException(string message) : BookingApplicationException(message);

public sealed class DependencyUnavailableException(string message) : BookingApplicationException(message);

/// <summary>Translated from EF's <c>DbUpdateConcurrencyException</c> by <c>EfUnitOfWork</c> so Application never references EF directly.</summary>
public sealed class ConcurrencyConflictException(string message) : BookingApplicationException(message);
