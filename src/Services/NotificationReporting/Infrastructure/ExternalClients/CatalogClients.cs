using System.Net.Http.Json;
using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Infrastructure.ExternalClients;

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

        return new CatalogUserDto(body.UserId, body.Email, body.Email);
    }
}

public sealed class CatalogEventClient(HttpClient httpClient) : ICatalogEventClient
{
    private sealed record TicketTypeResponse(Guid TicketTypeId, string Name, decimal Price, string Currency);
    private sealed record EventResponse(Guid EventId, Guid OwnerId, string Title, List<TicketTypeResponse>? TicketTypes);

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

        var ticketTypes = (body.TicketTypes ?? [])
            .Select(t => new CatalogTicketTypeDto(t.TicketTypeId, t.Name, t.Price, t.Currency))
            .ToList();

        return new CatalogEventDto(body.EventId, body.OwnerId, body.Title, ticketTypes);
    }
}
