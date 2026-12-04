using System.Text.Json;
using Confluent.Kafka;
using Demo.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Demo.Infrastructure.Kafka;

public sealed class OrderCreatedConsumer(IOptions<KafkaSettings> options, ILogger<OrderCreatedConsumer> logger) : BackgroundService
{
    // Consume() blocks, so run it on a dedicated thread instead of the thread pool
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Factory.StartNew(() => ConsumeLoop(stoppingToken), stoppingToken,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private void ConsumeLoop(CancellationToken ct)
    {
        var settings = options.Value;
        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = settings.BootstrapServers,
            GroupId = settings.GroupId,
            EnableAutoCommit = false,
            AutoOffsetReset = AutoOffsetReset.Earliest
        })
        .SetErrorHandler((_, e) => logger.LogError("Kafka consumer error: {Reason}", e.Reason))
        .Build();

        consumer.Subscribe(settings.OrdersTopic);
        logger.LogInformation("Subscribed to {Topic} as group {Group}", settings.OrdersTopic, settings.GroupId);

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = consumer.Consume(ct);
                if (result?.Message is null) continue;

                try
                {
                    var evt = JsonSerializer.Deserialize<OrderCreatedEvent>(result.Message.Value);
                    logger.LogInformation("Kafka: order {OrderId} for {Customer} ({Amount})", evt?.OrderId, evt?.Customer, evt?.Amount);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed processing Kafka message at offset {Offset}", result.Offset.Value);
                }

                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            consumer.Close();
        }
    }
}