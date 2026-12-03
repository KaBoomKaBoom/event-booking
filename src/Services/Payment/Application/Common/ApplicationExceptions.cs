namespace EventBooking.Payment.Application.Common;

public abstract class PaymentApplicationException(string message) : Exception(message);

public sealed class ValidationFailedException(string message) : PaymentApplicationException(message);

public sealed class ResourceNotFoundException(string message) : PaymentApplicationException(message);

public sealed class ConflictException(string message) : PaymentApplicationException(message);

public sealed class ForbiddenException(string message) : PaymentApplicationException(message);
