namespace PowerManagement.Core.Contracts;

public interface IActivityMonitor
{
    bool IsIdle { get; }
    TimeSpan IdleTime { get; }
    bool IsEnabled { get; }
    event EventHandler<ActivityStateChangedEventArgs>? ActivityStateChanged;
    void Start();
    void Stop();
    void UpdateThreshold(TimeSpan threshold);
    void SetEnabled(bool enabled);
}

public class ActivityStateChangedEventArgs : EventArgs
{
    public bool IsIdle { get; set; }
    public TimeSpan IdleTime { get; set; }
}
