namespace Demo.Core;

public record SendNotificationCommand(Guid OrderId, string Message);