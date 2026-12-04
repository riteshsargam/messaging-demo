using Demo.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Demo.Api.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController(
    IKafkaProducer kafka,
    IRabbitPublisher rabbit,
    IOptions<KafkaSettings> kafkaSettings,
    IOptions<RabbitMqSettings> rabbitSettings) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<OrderCreatedEvent>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken ct)
    {
        var evt = new OrderCreatedEvent(Guid.NewGuid(), request.Customer, request.Amount, DateTimeOffset.UtcNow);

        await kafka.PublishAsync(kafkaSettings.Value.OrdersTopic, evt.OrderId.ToString(), evt, ct);
        await rabbit.PublishAsync(rabbitSettings.Value.NotificationsQueue,
            new SendNotificationCommand(evt.OrderId, $"Order received for {request.Customer}"), ct);

        return Accepted(evt);
    }
}