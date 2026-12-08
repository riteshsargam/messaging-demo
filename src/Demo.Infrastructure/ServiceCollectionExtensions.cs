using Demo.Core;
using Demo.Infrastructure.Data;
using Demo.Infrastructure.Kafka;
using Demo.Infrastructure.RabbitMq;
using Demo.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Demo.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not configured.");

        services.Configure<KafkaSettings>(
            configuration.GetSection("Kafka"));

        services.Configure<RabbitMqSettings>(
            configuration.GetSection("RabbitMq"));

        services.AddDbContext<OrderDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddSingleton<IKafkaProducer, KafkaProducer>();

        services.AddSingleton<IConnection>(serviceProvider =>
        {
            var settings = serviceProvider
                .GetRequiredService<
                    IOptions<RabbitMqSettings>>()
                .Value;

            var factory = new ConnectionFactory
            {
                HostName = settings.HostName,
                Port = settings.Port,
                UserName = settings.UserName,
                Password = settings.Password
            };

            return factory
                .CreateConnectionAsync()
                .GetAwaiter()
                .GetResult();
        });

        services.AddSingleton<IRabbitPublisher, RabbitPublisher>();

        services.AddHostedService<OrderCreatedConsumer>();
        services.AddHostedService<NotificationConsumer>();
        services.AddHostedService<OutboxPublisherBackgroundService>();

        return services;
    }
}