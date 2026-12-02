namespace EventBooking.CatalogIdentity.Application.Users.Commands;

public sealed record LogoutCommand(string? SessionRawToken, string? RefreshRawToken);
