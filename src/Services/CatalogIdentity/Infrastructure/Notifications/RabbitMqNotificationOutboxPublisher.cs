using System.Text.Json;
using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

namespace EventBooking.CatalogIdentity.Infrastructure.Notifications;

/// <summary>
/// Polls the local outbox table and publishes claimed-but-unpublished rows to the single durable
/// notification queue with publisher confirms, marking each row published only once the broker confirms
/// (CLAUDE.md "Notification publishers use durable messages and publisher confirms"). Rows that fail
/// past <see cref="MaxAttempts"/> are left unpublished with their last error recorded rather than
/// retried forever ("dead-lettered" at the outbox level; no RabbitMQ DLX is configured yet, which is a
/// documented gap — see docs/components/catalog-identity-service.md).
/// </summary>
public sealed class RabbitMqNotificationOutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqNotificationOutboxPublisher> logger) : BackgroundService
{
    private const int MaxAttempts = 10;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Notification outbox publish cycle failed; will retry after the poll interval.");
                await DisposeChannelAsync();
            }

            await Task.Delay(PollInterval, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
        }

        await DisposeChannelAsync();
    }

    private async Task PublishBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        var pending = await dbContext.NotificationOutbox
            .Where(o => o.PublishedAt == null && o.Attempts < MaxAttempts)
            .OrderBy(o => o.OccurredAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return;
        }

        var channel = await EnsureChannelAsync(cancellationToken);

        foreach (var row in pending)
        {
            try
            {
                var payloadElement = JsonSerializer.Deserialize<JsonElement>(row.PayloadJson);
                var envelope = new NotificationMessageEnvelope<JsonElement>(
                    row.Id, row.MessageType, row.Version, row.OccurredAt, row.Producer, row.CorrelationId, row.IdempotencyKey, payloadElement);
                var body = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);

                var properties = new BasicProperties
                {
                    Persistent = true,
                    ContentType = "application/json",
                    MessageId = row.Id.ToString(),
                };

                await channel.BasicPublishAsync(
                    exchange: string.Empty,
                    routingKey: options.Value.QueueName,
                    mandatory: true,
                    basicProperties: properties,
                    body: body,
                    cancellationToken: cancellationToken);

                row.PublishedAt = DateTimeOffset.UtcNow;
                row.LastError = null;
            }
            catch (Exception ex)
            {
                row.Attempts++;
                row.LastError = ex.Message;
                logger.LogWarning(ex, "Failed to publish notification outbox row {RowId} (attempt {Attempt}).", row.Id, row.Attempts);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<IChannel> EnsureChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        await DisposeChannelAsync();

        var factory = new ConnectionFactory
        {
            HostName = options.Value.HostName,
            Port = options.Value.Port,
            UserName = options.Value.UserName,
            Password = options.Value.Password,
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), cancellationToken);
        await _channel.QueueDeclareAsync(options.Value.QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);

        return _channel;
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
