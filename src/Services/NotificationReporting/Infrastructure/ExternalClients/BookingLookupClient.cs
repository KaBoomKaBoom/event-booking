using System.Net.Http.Json;
using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Infrastructure.ExternalClients;

public sealed class BookingLookupClient(HttpClient httpClient) : IBookingLookupClient
{
    private sealed record BookingResponse(Guid BookingId, Guid UserId, Guid EventId, string Status);

    public async Task<BookingLookupDto?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"/api/internal/bookings/{bookingId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<BookingResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Booking lookup response was empty.");

        return new BookingLookupDto(body.BookingId, body.UserId, body.EventId, body.Status);
    }
}
