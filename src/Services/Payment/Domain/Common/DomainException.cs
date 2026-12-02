namespace EventBooking.Payment.Domain.Common;

public abstract class DomainException(string message) : Exception(message);

public sealed class DomainValidationException(string message) : DomainException(message);

public sealed class InvalidStateTransitionException(string message) : DomainException(message);
