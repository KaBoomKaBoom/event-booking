using System.Net.Http.Json;
using EventBooking.Booking.Application.Abstractions;

namespace EventBooking.Booking.Infrastructure.ExternalClients;

/// <summary>Internal REST read from Catalog & Identity's GET /api/internal/events/{id}; registered through AddInternalRestClient (Polly + correlation + service credential).</summary>
public sealed class CatalogEventClient(HttpClient httpClient) : ICatalogEventClient
{
    private sealed record TicketTypeResponse(Guid TicketTypeId, string Name, decimal Price, string Currency, int Quantity, DateTimeOffset SalesStart, DateTimeOffset SalesEnd);

    private sealed record EventResponse(
        Guid EventId, Guid OwnerId, string Status, string Title, string Description, string Venue,
        DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Category, string City, string AdmissionMode,
        List<TicketTypeResponse> TicketTypes);

    public async Task<CatalogEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"/api/internal/events/{eventId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<EventResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Catalog event response was empty.");

        return new CatalogEventDto(
            body.EventId,
            body.Title,
            body.Status == "Published",
            body.StartsAt,
            body.TicketTypes.Select(t => new CatalogTicketTypeDto(t.TicketTypeId, t.Name, t.Price, t.Currency, t.Quantity)).ToList());
    }
}

/// <summary>Internal REST read from Catalog & Identity's GET /api/internal/users/{id}.</summary>
public sealed class CatalogUserClient(HttpClient httpClient) : ICatalogUserClient
{
    private sealed record UserResponse(Guid UserId, string Email, string Role, string Status);

    public async Task<CatalogUserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"/api/internal/users/{userId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<UserResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Catalog user response was empty.");

        return new CatalogUserDto(body.UserId, body.Email, body.Role, body.Status);
    }
}
