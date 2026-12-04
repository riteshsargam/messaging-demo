namespace Demo.Core;

public class KafkaSettings
{
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string OrdersTopic { get; set; } = "orders";
    public string GroupId { get; set; } = "demo-order-consumer";
}