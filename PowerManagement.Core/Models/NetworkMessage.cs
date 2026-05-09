namespace PowerManagement.Core.Models;

public class NetworkMessage
{
    public MessageType Type { get; set; }
    public string? Payload { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

public enum MessageType
{
    Heartbeat,
    StatusUpdate,
    Connect,
    Disconnect
}
