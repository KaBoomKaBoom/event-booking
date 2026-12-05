using EventBooking.BuildingBlocks.Contracts;
using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Domain.Notifications;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>
/// Observer subscriber: turns a consumed message into channel-shaped notifications (via the Factory
/// Method <see cref="NotificationCreator"/> family) and records a delivery row per channel attempted.
/// Email is mandatory whenever a usable address exists; Sms/Push only fire when the recipient's stored
/// preferences enable them and a contact value is present (CLAUDE.md "SMS and push are simulated
/// optional channels").
/// </summary>
public sealed class NotificationSendingSubscriber(
    INotificationPreferencesRepository preferencesRepository,
    INotificationDeliveryRepository deliveryRepository,
    IEnumerable<NotificationCreator> creators,
    INotificationSender sender,
    IBookingLookupClient bookingLookupClient,
    ICatalogUserClient catalogUserClient,
    IClock clock) : INotificationEventSubscriber
{
    public async Task HandleUserRegisteredAsync(UserRegisteredPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken)
    {
        var preferences = await preferencesRepository.GetByUserIdAsync(payload.UserId, cancellationToken);
        if (preferences is null)
        {
            preferences = NotificationPreferences.CreateDefault(payload.UserId, payload.Email);
            preferences.UpdateChannelPreferences(payload.Preferences.SmsEnabled, payload.Preferences.PushEnabled);
            await preferencesRepository.AddAsync(preferences, cancellationToken);
        }

        await SendToAsync(preferences, new NotificationContent("Welcome to Event Booking", $"Hi {payload.DisplayName}, your account is ready."), messageId, cancellationToken);
    }

    public Task HandleTicketIssuedAsync(TicketIssuedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        SendForBookingAsync(
            payload.BookingId,
            new NotificationContent("Your ticket is ready", $"Your ticket (QR code {payload.QrCode}) has been issued."),
            messageId, cancellationToken);

    public Task HandleBookingCancelledAsync(BookingCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        SendForBookingAsync(
            payload.BookingId,
            new NotificationContent("Your booking was cancelled", $"Reason: {payload.Reason}."),
            messageId, cancellationToken);

    public Task HandlePaymentFailedAsync(PaymentFailedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        SendForBookingAsync(
            payload.BookingId,
            new NotificationContent("Payment failed", $"Your payment could not be completed ({payload.ReasonCode})."),
            messageId, cancellationToken);

    public Task HandleRefundCompletedAsync(RefundCompletedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        SendForBookingAsync(
            payload.BookingId,
            new NotificationContent("Refund completed", $"A refund of {payload.Amount} {payload.Currency} has been processed."),
            messageId, cancellationToken);

    // HandleEventCancelledAsync is intentionally left at its default no-op: EventCancelledPayload carries
    // no list of affected ticket holders, and Booking exposes no "attendees for event" internal endpoint
    // in this slice — fanning this out to every attendee is a documented gap, not a silent omission.

    private async Task SendForBookingAsync(Guid bookingId, NotificationContent content, Guid messageId, CancellationToken cancellationToken)
    {
        var booking = await bookingLookupClient.GetBookingAsync(bookingId, cancellationToken);
        if (booking is null)
        {
            return;
        }

        var preferences = await preferencesRepository.GetByUserIdAsync(booking.UserId, cancellationToken);
        if (preferences is null)
        {
            var user = await catalogUserClient.GetUserAsync(booking.UserId, cancellationToken);
            if (user is null)
            {
                return;
            }

            preferences = NotificationPreferences.CreateDefault(booking.UserId, user.Email);
            await preferencesRepository.AddAsync(preferences, cancellationToken);
        }

        await SendToAsync(preferences, content, messageId, cancellationToken);
    }

    private async Task SendToAsync(NotificationPreferences preferences, NotificationContent content, Guid messageId, CancellationToken cancellationToken)
    {
        await SendChannelAsync(NotificationChannel.Email, preferences.EmailAddress, preferences.UserId, content, messageId, cancellationToken);

        // InApp is mandatory like Email - it backs the notification inbox and is never gated by
        // preferences (derived decision, not source-defined; see docs/components/notification-reporting-service.md).
        await SendChannelAsync(NotificationChannel.InApp, preferences.UserId.ToString(), preferences.UserId, content, messageId, cancellationToken);

        if (preferences.SmsEnabled && !string.IsNullOrWhiteSpace(preferences.PhoneNumber))
        {
            await SendChannelAsync(NotificationChannel.Sms, preferences.PhoneNumber, preferences.UserId, content, messageId, cancellationToken);
        }

        if (preferences.PushEnabled)
        {
            await SendChannelAsync(NotificationChannel.Push, preferences.UserId.ToString(), preferences.UserId, content, messageId, cancellationToken);
        }
    }

    private async Task SendChannelAsync(NotificationChannel channel, string recipientContact, Guid userId, NotificationContent content, Guid messageId, CancellationToken cancellationToken)
    {
        var creator = creators.First(c => c.Channel == channel);
        var product = creator.Create(userId, recipientContact, content);

        var now = clock.UtcNow;
        var succeeded = await sender.SendAsync(product, cancellationToken);

        var delivery = succeeded
            ? NotificationDelivery.Sent(messageId, userId, channel, content.Subject, content.Body, now)
            : NotificationDelivery.Failed(messageId, userId, channel, "simulated_provider_failure", content.Subject, content.Body, now);

        await deliveryRepository.AddAsync(delivery, cancellationToken);
    }
}
