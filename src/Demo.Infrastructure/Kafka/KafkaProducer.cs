using System.Text.Json;
using Confluent.Kafka;
using Demo.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Demo.Infrastructure.Kafka;

public sealed class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducer> _logger;

    public KafkaProducer(IOptions<KafkaSettings> options, ILogger<KafkaProducer> logger)
    {
        _logger = logger;
        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true
        })
        .SetErrorHandler((_, e) => _logger.LogError("Kafka producer error: {Reason}", e.Reason))
        .Build();
    }

    public async Task PublishAsync<T>(string topic, string key, T payload, CancellationToken ct = default)
    {
        var result = await _producer.ProduceAsync(topic,
            new Message<string, string> { Key = key, Value = JsonSerializer.Serialize(payload) }, ct);
        _logger.LogInformation("Produced to {Topic} [{Partition}@{Offset}]", result.Topic, result.Partition.Value, result.Offset.Value);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}