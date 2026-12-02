namespace EventBooking.NotificationReporting.Domain.Common;

public abstract class DomainException(string message) : Exception(message);

public sealed class DomainValidationException(string message) : DomainException(message);
