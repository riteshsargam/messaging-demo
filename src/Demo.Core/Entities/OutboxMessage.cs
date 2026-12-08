namespace Demo.Core.Entities;

public class OutboxMessage
{
    public Guid Id { get; set; }
    public string Destination { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public string? Error { get; set; }
}