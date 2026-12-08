using System.Text.Json;
using Demo.Core;
using Demo.Core.Entities;
using Demo.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Demo.Infrastructure.Services;

public sealed class OutboxPublisherBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxPublisherBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Outbox publisher started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while processing outbox messages");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }

        logger.LogInformation("Outbox publisher stopped");
    }

    private async Task ProcessPendingMessagesAsync(
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<OrderDbContext>();

        var kafka = scope.ServiceProvider
            .GetRequiredService<IKafkaProducer>();

        var rabbit = scope.ServiceProvider
            .GetRequiredService<IRabbitPublisher>();

        var kafkaSettings = scope.ServiceProvider
            .GetRequiredService<
                Microsoft.Extensions.Options.IOptions<KafkaSettings>>();

        var rabbitSettings = scope.ServiceProvider
            .GetRequiredService<
                Microsoft.Extensions.Options.IOptions<RabbitMqSettings>>();

        var messages = await db.OutboxMessages
            .Where(message => message.PublishedAt == null)
            .OrderBy(message => message.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await PublishMessageAsync(
                    message,
                    kafka,
                    rabbit,
                    kafkaSettings.Value,
                    rabbitSettings.Value,
                    cancellationToken);

                message.PublishedAt = DateTimeOffset.UtcNow;
                message.Error = null;

                await db.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Published outbox message {MessageId} to {Destination}",
                    message.Id,
                    message.Destination);
            }
            catch (Exception ex)
            {
                message.Error = ex.Message;

                await db.SaveChangesAsync(cancellationToken);

                logger.LogError(
                    ex,
                    "Failed to publish outbox message {MessageId} to {Destination}",
                    message.Id,
                    message.Destination);
            }
        }
    }

    private static async Task PublishMessageAsync(
        OutboxMessage message,
        IKafkaProducer kafka,
        IRabbitPublisher rabbit,
        KafkaSettings kafkaSettings,
        RabbitMqSettings rabbitSettings,
        CancellationToken cancellationToken)
    {
        if (message.Destination.Equals(
                "Kafka",
                StringComparison.OrdinalIgnoreCase))
        {
            var orderEvent =
                JsonSerializer.Deserialize<OrderCreatedEvent>(
                    message.Payload)
                ?? throw new InvalidOperationException(
                    "Kafka outbox payload could not be deserialized.");

            await kafka.PublishAsync(
                kafkaSettings.OrdersTopic,
                orderEvent.OrderId.ToString(),
                orderEvent,
                cancellationToken);

            return;
        }

        if (message.Destination.Equals(
                "RabbitMQ",
                StringComparison.OrdinalIgnoreCase))
        {
            var notification =
                JsonSerializer.Deserialize<SendNotificationCommand>(
                    message.Payload)
                ?? throw new InvalidOperationException(
                    "RabbitMQ outbox payload could not be deserialized.");

            await rabbit.PublishAsync(
                rabbitSettings.NotificationsQueue,
                notification,
                cancellationToken);

            return;
        }

        throw new InvalidOperationException(
            $"Unsupported outbox destination: {message.Destination}");
    }
}