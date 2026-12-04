using Demo.Core;
using Demo.Infrastructure.Kafka;
using Demo.Infrastructure.RabbitMq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Demo.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<KafkaSettings>(config.GetSection("Kafka"));
        services.Configure<RabbitMqSettings>(config.GetSection("RabbitMq"));

        services.AddSingleton<IKafkaProducer, KafkaProducer>();
        services.AddHostedService<OrderCreatedConsumer>();

        services.AddSingleton<IConnection>(sp =>
        {
            var s = sp.GetRequiredService<IOptions<RabbitMqSettings>>().Value;
            var factory = new ConnectionFactory
            {
                HostName = s.HostName,
                Port = s.Port,
                UserName = s.UserName,
                Password = s.Password
            };
            return factory.CreateConnectionAsync().GetAwaiter().GetResult();
        });
        services.AddSingleton<IRabbitPublisher, RabbitPublisher>();
        services.AddHostedService<NotificationConsumer>();

        return services;
    }
}