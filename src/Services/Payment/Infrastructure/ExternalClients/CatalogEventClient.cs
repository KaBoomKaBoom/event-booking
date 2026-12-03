using System.Net;
using System.Net.Http.Json;
using EventBooking.Payment.Application.Abstractions;

namespace EventBooking.Payment.Infrastructure.ExternalClients;

public sealed class CatalogEventClient(HttpClient httpClient) : ICatalogEventClient
{
    private sealed record EventResponse(Guid EventId, Guid OwnerId);

    public async Task<CatalogEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"/api/internal/events/{eventId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<EventResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Catalog event response was empty.");

        return new CatalogEventDto(body.EventId, body.OwnerId);
    }
}
