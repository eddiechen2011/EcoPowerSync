namespace PowerManagement.Core.Models;

public enum ActivitySensitivity
{
    Low = 0,
    Medium = 1,
    High = 2
}

public class AppConfig
{
    public bool IsHost { get; set; } = true;
    public string ServerAddress { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 9527;
    public int IdleThresholdSeconds { get; set; } = 300;
    public PowerPlanType ActivePowerPlan { get; set; } = PowerPlanType.HighPerformance;
    public PowerPlanType IdlePowerPlan { get; set; } = PowerPlanType.PowerSaver;
    public bool StartWithWindows { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public bool AutoConnect { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
    public int HeartbeatIntervalSeconds { get; set; } = 5;
    public int HeartbeatTimeoutSeconds { get; set; } = 30;
    public bool EnableLocalActivityDetection { get; set; } = true;
    public int LocalIdleThresholdSeconds { get; set; } = 300;
    public ActivitySensitivity ActivitySensitivity { get; set; } = ActivitySensitivity.Medium;

    public void CopyTo(AppConfig target)
    {
        target.IsHost = IsHost;
        target.ServerAddress = ServerAddress;
        target.Port = Port;
        target.IdleThresholdSeconds = IdleThresholdSeconds;
        target.ActivePowerPlan = ActivePowerPlan;
        target.IdlePowerPlan = IdlePowerPlan;
        target.StartWithWindows = StartWithWindows;
        target.MinimizeToTray = MinimizeToTray;
        target.StartMinimized = StartMinimized;
        target.AutoConnect = AutoConnect;
        target.ShowNotifications = ShowNotifications;
        target.HeartbeatIntervalSeconds = HeartbeatIntervalSeconds;
        target.HeartbeatTimeoutSeconds = HeartbeatTimeoutSeconds;
        target.EnableLocalActivityDetection = EnableLocalActivityDetection;
        target.LocalIdleThresholdSeconds = LocalIdleThresholdSeconds;
        target.ActivitySensitivity = ActivitySensitivity;
    }
}
