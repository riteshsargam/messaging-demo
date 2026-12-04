namespace Demo.Core;

public interface IRabbitPublisher
{
    Task PublishAsync<T>(string queue, T payload, CancellationToken ct = default);
}