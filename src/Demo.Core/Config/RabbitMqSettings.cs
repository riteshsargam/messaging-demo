namespace Demo.Core;

public class RabbitMqSettings
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "demo";
    public string Password { get; set; } = "demo";
    public string NotificationsQueue { get; set; } = "notifications";
}