namespace Demo.Core;

public record OrderCreatedEvent(Guid OrderId, string Customer, decimal Amount, DateTimeOffset CreatedAt);