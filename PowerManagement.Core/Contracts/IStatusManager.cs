using PowerManagement.Core.Models;

namespace PowerManagement.Core.Contracts;

public interface IStatusManager
{
    bool IsAnyoneActive { get; }
    bool HostIsActive { get; }
    IReadOnlyList<ClientInfo> ActiveClients { get; }
    event EventHandler<SystemStatusChangedEventArgs>? SystemStatusChanged;
    void Initialize();
}

public class SystemStatusChangedEventArgs : EventArgs
{
    public bool IsAnyoneActive { get; }
    public bool HostIsActive { get; }
    public IReadOnlyList<ClientInfo> ActiveClients { get; }
    public PowerPlanType RecommendedPlan { get; }

    public SystemStatusChangedEventArgs(bool isAnyoneActive, bool hostIsActive, IReadOnlyList<ClientInfo> activeClients, PowerPlanType recommendedPlan)
    {
        IsAnyoneActive = isAnyoneActive;
        HostIsActive = hostIsActive;
        ActiveClients = activeClients;
        RecommendedPlan = recommendedPlan;
    }
}
