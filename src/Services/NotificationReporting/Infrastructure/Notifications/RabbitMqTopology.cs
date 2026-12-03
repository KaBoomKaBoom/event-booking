using RabbitMQ.Client;

namespace EventBooking.NotificationReporting.Infrastructure.Notifications;

/// <summary>
/// Declares the shared durable notification queue plus its dead-letter exchange/queue so an exhausted or
/// failed message (nacked without requeue by the consumer, or never published) lands in
/// <c>{queueName}.dlq</c> instead of being dropped. Called identically by every producer/consumer that
/// opens a channel against this queue (Catalog and Booking publishers, Notification &amp; Reporting's
/// consumer) so the topology is consistent regardless of which service starts first.
/// </summary>
public static class RabbitMqTopology
{
    public static async Task DeclareAsync(IChannel channel, string queueName, CancellationToken cancellationToken)
    {
        var deadLetterExchange = $"{queueName}.dlx";
        var deadLetterQueue = $"{queueName}.dlq";

        await channel.ExchangeDeclareAsync(deadLetterExchange, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(deadLetterQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(deadLetterQueue, deadLetterExchange, routingKey: string.Empty, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-dead-letter-exchange"] = deadLetterExchange },
            cancellationToken: cancellationToken);
    }
}
