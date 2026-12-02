namespace EventBooking.CatalogIdentity.Application.Users.Queries;

/// <summary>
/// Backs the Gateway's "validate the secure session cookie against the Catalog session/authentication
/// endpoint... forward authenticated user context" flow (06-api-gateway-specification.md). The raw
/// cookie value is hashed and checked here, never by any other service, since only Catalog owns
/// Sessions.
/// </summary>
public sealed record ValidateSessionQuery(string RawSessionToken);

public sealed record SessionValidationResult(bool Valid, Guid? UserId, string? Role, string? Status);
