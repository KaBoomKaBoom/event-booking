namespace EventBooking.CatalogIdentity.Api.Contracts;

public sealed record RegisterRequest(string Email, string Password, string DisplayName);

public sealed record RegisterResponse(Guid UserId);

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(Guid UserId, string Role);
