namespace EventBooking.NotificationReporting.Application.Common;

public abstract class NotificationApplicationException(string message) : Exception(message);

public sealed class ValidationFailedException(string message) : NotificationApplicationException(message);

public sealed class ResourceNotFoundException(string message) : NotificationApplicationException(message);

public sealed class ForbiddenException(string message) : NotificationApplicationException(message);
