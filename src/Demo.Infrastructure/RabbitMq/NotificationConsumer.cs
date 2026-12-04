using System.Text.Json;
using Demo.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Demo.Infrastructure.RabbitMq;

public sealed class NotificationConsumer(
    IConnection connection,
    IOptions<RabbitMqSettings> options,
    ILogger<NotificationConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var queue = options.Value.NotificationsQueue;
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.BasicQosAsync(0, 10, false, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var cmd = JsonSerializer.Deserialize<SendNotificationCommand>(ea.Body.Span);
                logger.LogInformation("RabbitMQ: notify order {OrderId}: {Message}", cmd?.OrderId, cmd?.Message);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed processing notification");
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(queue, autoAck: false, consumer, ct);
        logger.LogInformation("Consuming RabbitMQ queue {Queue}", queue);

        try { await Task.Delay(Timeout.Infinite, ct); }
        catch (OperationCanceledException) { }
    }
}