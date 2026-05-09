using PowerManagement.Core.Models;

namespace PowerManagement.Core.Contracts;

public interface IPowerPlanManager
{
    PowerPlanType CurrentPlan { get; }
    Task InitializeAsync();
    Task<bool> SetPowerPlanAsync(PowerPlanType planType);
    Task<PowerPlanType> GetCurrentPlanAsync();
    event EventHandler<PowerPlanChangedEventArgs>? PowerPlanChanged;
}

public class PowerPlanChangedEventArgs : EventArgs
{
    public PowerPlanType NewPlan { get; set; }
    public PowerPlanType OldPlan { get; set; }
}
