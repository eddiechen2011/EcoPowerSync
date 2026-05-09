using PowerManagement.Core.Models;

namespace PowerManagement.Host.Models;

public class AppSettings
{
    public int IdleThresholdMinutes { get; set; } = 5;
    public PowerPlanType ActivePowerPlan { get; set; } = PowerPlanType.HighPerformance;
    public PowerPlanType IdlePowerPlan { get; set; } = PowerPlanType.PowerSaver;
    public int ServerPort { get; set; } = 5000;
    public bool StartWithWindows { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
}
