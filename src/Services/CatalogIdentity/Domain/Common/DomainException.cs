namespace EventBooking.CatalogIdentity.Domain.Common;

/// <summary>Base type for every rule violation raised inside the Catalog & Identity domain.</summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>Raised when an aggregate cannot be constructed or mutated into a valid state.</summary>
public sealed class DomainValidationException(string message) : DomainException(message);

/// <summary>Raised when a caller attempts to act on an aggregate they do not own.</summary>
public sealed class OwnershipViolationException(string message) : DomainException(message);

/// <summary>Raised when an operation is attempted from a state that does not permit it.</summary>
public sealed class InvalidStateTransitionException(string message) : DomainException(message);
