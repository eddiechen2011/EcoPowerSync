namespace PowerManagement.Core.Models;

public class ClientInfo
{
    public string ClientId { get; set; } = Guid.NewGuid().ToString();
    public string MachineName { get; set; } = Environment.MachineName;
    public bool IsActive { get; set; }
    public DateTime LastHeartbeat { get; set; }
    public TimeSpan IdleTime { get; set; }
}
