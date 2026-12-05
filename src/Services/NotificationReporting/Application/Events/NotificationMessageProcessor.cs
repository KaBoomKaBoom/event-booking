using EventBooking.BuildingBlocks.Contracts;
using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>
/// The RabbitMQ consumer's single entry point into Application. Checks the dedup store first (CLAUDE.md
/// "duplicate delivery must be harmless"), fans the message out to every Observer subscriber, then
/// commits the processed-message row in the same <see cref="IUnitOfWork.SaveChangesAsync"/> call as
/// every subscriber side effect — so the broker ack the Infrastructure layer sends afterwards always
/// corresponds to a durably-committed local effect.
/// </summary>
public sealed class NotificationMessageProcessor(IProcessedMessageStore processedMessageStore, NotificationEventPublisher publisher, IUnitOfWork unitOfWork)
{
    public async Task<bool> ProcessAsync(Guid messageId, string messageType, Guid correlationId, object payload, CancellationToken cancellationToken)
    {
        if (await processedMessageStore.IsProcessedAsync(messageId, cancellationToken))
        {
            return false;
        }

        switch (payload)
        {
            case UserRegisteredPayload p:
                await publisher.PublishUserRegisteredAsync(p, messageId, correlationId, cancellationToken);
                break;
            case EventCancelledPayload p:
                await publisher.PublishEventCancelledAsync(p, messageId, correlationId, cancellationToken);
                break;
            case TicketIssuedPayload p:
                await publisher.PublishTicketIssuedAsync(p, messageId, correlationId, cancellationToken);
                break;
            case BookingCancelledPayload p:
                await publisher.PublishBookingCancelledAsync(p, messageId, correlationId, cancellationToken);
                break;
            case PaymentFailedPayload p:
                await publisher.PublishPaymentFailedAsync(p, messageId, correlationId, cancellationToken);
                break;
            case RefundCompletedPayload p:
                await publisher.PublishRefundCompletedAsync(p, messageId, correlationId, cancellationToken);
                break;
            case TicketScannedPayload p:
                await publisher.PublishTicketScannedAsync(p, messageId, correlationId, cancellationToken);
                break;
            default:
                throw new InvalidOperationException($"Unrecognized notification payload type '{payload.GetType().Name}'.");
        }

        await processedMessageStore.MarkProcessedAsync(messageId, messageType, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
