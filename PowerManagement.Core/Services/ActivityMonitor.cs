using System.Runtime.InteropServices;
using PowerManagement.Core.Contracts;

namespace PowerManagement.Core.Services;

public class ActivityMonitor : IActivityMonitor, IDisposable
{
    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }

    private readonly System.Timers.Timer _timer;
    private TimeSpan _idleThreshold;
    private bool _isIdle;
    private bool _isEnabled = true;
    private bool _disposed;

    public bool IsIdle => _isEnabled ? _isIdle : true;
    public TimeSpan IdleTime { get; private set; }
    public bool IsEnabled => _isEnabled;

    public event EventHandler<ActivityStateChangedEventArgs>? ActivityStateChanged;

    public ActivityMonitor(TimeSpan? idleThreshold = null)
    {
        _idleThreshold = idleThreshold ?? TimeSpan.FromMinutes(5);
        _timer = new System.Timers.Timer(1000);
        _timer.Elapsed += OnTimerElapsed;
        _isIdle = false;
    }

    public void Start()
    {
        if (!_timer.Enabled)
        {
            _timer.Start();
        }
    }

    public void Stop()
    {
        if (_timer.Enabled)
        {
            _timer.Stop();
        }
    }

    public void UpdateThreshold(TimeSpan threshold)
    {
        _idleThreshold = threshold;
    }

    public void SetEnabled(bool enabled)
    {
        _isEnabled = enabled;
        if (!enabled)
        {
            _isIdle = true;
            OnActivityStateChanged(true, IdleTime);
        }
    }

    private void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        var idleTime = GetIdleTime();
        IdleTime = idleTime;

        if (!_isEnabled)
        {
            if (!_isIdle)
            {
                _isIdle = true;
                OnActivityStateChanged(true, idleTime);
            }
            return;
        }

        var currentlyIdle = idleTime >= _idleThreshold;

        if (currentlyIdle != _isIdle)
        {
            _isIdle = currentlyIdle;
            OnActivityStateChanged(currentlyIdle, idleTime);
        }
    }

    private TimeSpan GetIdleTime()
    {
        var lastInputInfo = new LASTINPUTINFO();
        lastInputInfo.cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>();

        if (GetLastInputInfo(ref lastInputInfo))
        {
            var idleMilliseconds = Environment.TickCount - lastInputInfo.dwTime;
            if (idleMilliseconds < 0)
            {
                idleMilliseconds += int.MaxValue + 1L;
            }
            return TimeSpan.FromMilliseconds(idleMilliseconds);
        }

        return TimeSpan.Zero;
    }

    protected virtual void OnActivityStateChanged(bool isIdle, TimeSpan idleTime)
    {
        ActivityStateChanged?.Invoke(this, new ActivityStateChangedEventArgs
        {
            IsIdle = isIdle,
            IdleTime = idleTime
        });
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _timer.Stop();
            _timer.Dispose();
            _disposed = true;
        }
    }
}
