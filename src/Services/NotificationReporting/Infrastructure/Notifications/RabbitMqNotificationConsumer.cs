using System.Text.Json;
using EventBooking.BuildingBlocks.Contracts;
using EventBooking.NotificationReporting.Application.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EventBooking.NotificationReporting.Infrastructure.Notifications;

/// <summary>
/// The single RabbitMQ consumer for the whole platform (CLAUDE.md "Notification & Reporting is the sole
/// consumer"). Acks only after <see cref="NotificationMessageProcessor"/> commits the dedup row and
/// every subscriber side effect in one transaction — so a crash between delivery and commit leaves the
/// message unacked and it is redelivered, never silently lost. A message that throws after that point is
/// nacked without requeue; <see cref="RabbitMqTopology"/> configures the main queue's dead-letter
/// exchange, so a nacked-without-requeue message lands in <c>{queueName}.dlq</c> for manual inspection
/// and replay rather than being dropped.
/// </summary>
public sealed class RabbitMqNotificationConsumer(
    IServiceScopeFactory scopeFactory, IOptions<RabbitMqOptions> options, ILogger<RabbitMqNotificationConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Notification consumer connection failed; reconnecting shortly.");
                await DisposeChannelAsync();
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
            }
        }

        await DisposeChannelAsync();
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = options.Value.HostName,
            Port = options.Value.Port,
            UserName = options.Value.UserName,
            Password = options.Value.Password,
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await RabbitMqTopology.DeclareAsync(_channel, options.Value.QueueName, stoppingToken);
        await _channel.BasicQosAsync(0, 10, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                await HandleMessageAsync(args.Body.ToArray(), stoppingToken);
                await _channel.BasicAckAsync(args.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to process a notification message; nacking without requeue.");
                await _channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
            }
        };

        await _channel.BasicConsumeAsync(options.Value.QueueName, autoAck: false, consumer, stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleMessageAsync(byte[] body, CancellationToken cancellationToken)
    {
        var envelope = JsonSerializer.Deserialize<NotificationMessageEnvelope<JsonElement>>(body, JsonOptions)
            ?? throw new InvalidOperationException("Could not deserialize the notification envelope.");

        object payload = envelope.MessageType switch
        {
            NotificationMessageTypes.UserRegistered => envelope.Payload.Deserialize<UserRegisteredPayload>(JsonOptions)!,
            NotificationMessageTypes.EventCancelled => envelope.Payload.Deserialize<EventCancelledPayload>(JsonOptions)!,
            NotificationMessageTypes.TicketIssued => envelope.Payload.Deserialize<TicketIssuedPayload>(JsonOptions)!,
            NotificationMessageTypes.BookingCancelled => envelope.Payload.Deserialize<BookingCancelledPayload>(JsonOptions)!,
            NotificationMessageTypes.PaymentFailed => envelope.Payload.Deserialize<PaymentFailedPayload>(JsonOptions)!,
            NotificationMessageTypes.RefundCompleted => envelope.Payload.Deserialize<RefundCompletedPayload>(JsonOptions)!,
            NotificationMessageTypes.TicketScanned => envelope.Payload.Deserialize<TicketScannedPayload>(JsonOptions)!,
            _ => throw new InvalidOperationException($"Unrecognized notification message type '{envelope.MessageType}'."),
        };

        using var scope = scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<NotificationMessageProcessor>();
        await processor.ProcessAsync(envelope.MessageId, envelope.MessageType, envelope.CorrelationId, payload, cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await DisposeChannelAsync();
        await base.StopAsync(cancellationToken);
    }

    private async Task DisposeChannelAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}
