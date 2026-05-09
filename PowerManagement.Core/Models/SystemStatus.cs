namespace PowerManagement.Core.Models;

public class SystemStatus
{
    public bool HostIsActive { get; set; }
    public List<ClientInfo> ConnectedClients { get; set; } = new();
    public bool IsAnyoneActive => HostIsActive || ConnectedClients.Any(c => c.IsActive);
    public PowerPlanType RecommendedPlan => IsAnyoneActive ? PowerPlanType.HighPerformance : PowerPlanType.PowerSaver;
}
