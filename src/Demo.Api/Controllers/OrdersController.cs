using System.Text.Json;
using Demo.Core;
using Demo.Core.Entities;
using Demo.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Demo.Api.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController(OrderDbContext db) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(
        typeof(OrderCreatedEvent),
        StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var orderEvent = new OrderCreatedEvent(
            Guid.NewGuid(),
            request.Customer,
            request.Amount,
            DateTimeOffset.UtcNow);

        var order = new Order
        {
            Id = orderEvent.OrderId,
            Customer = orderEvent.Customer,
            Amount = orderEvent.Amount,
            CreatedAt = orderEvent.CreatedAt
        };

        var notification = new SendNotificationCommand(
            orderEvent.OrderId,
            $"Order received for {request.Customer}");

        db.Orders.Add(order);

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Destination = "Kafka",
            MessageType = "OrderCreated",
            Payload = JsonSerializer.Serialize(orderEvent),
            CreatedAt = DateTimeOffset.UtcNow
        });

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Destination = "RabbitMQ",
            MessageType = "SendNotification",
            Payload = JsonSerializer.Serialize(notification),
            CreatedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);

        return Accepted(orderEvent);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<Order>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken)
    {
        var orders = await db.Orders
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(orders);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Order), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existingOrder => existingOrder.Id == id,
                cancellationToken);

        if (order is null)
        {
            return NotFound(new
            {
                Message = $"Order {id} was not found."
            });
        }

        return Ok(order);
    }
}