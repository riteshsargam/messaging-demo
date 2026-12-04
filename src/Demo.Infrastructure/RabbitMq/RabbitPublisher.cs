using System.Text.Json;
using Demo.Core;
using RabbitMQ.Client;

namespace Demo.Infrastructure.RabbitMq;

public sealed class RabbitPublisher(IConnection connection) : IRabbitPublisher
{
    public async Task PublishAsync<T>(string queue, T payload, CancellationToken ct = default)
    {
        // IChannel isn't safe for concurrent publishes, so use one per call
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);

        var body = JsonSerializer.SerializeToUtf8Bytes(payload);
        var props = new BasicProperties { Persistent = true, ContentType = "application/json" };
        await channel.BasicPublishAsync(string.Empty, queue, mandatory: false, props, body, ct);
    }
}