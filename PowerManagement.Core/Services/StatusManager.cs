using System.Collections.ObjectModel;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;

namespace PowerManagement.Core.Services;

public class StatusManager : IStatusManager
{
    private readonly IActivityMonitor _activityMonitor;
    private readonly IPowerPlanManager _powerPlanManager;
    private readonly INetworkServer _networkServer;
    private readonly ObservableCollection<ClientInfo> _activeClients = new();
    private readonly object _lock = new();
    private System.Timers.Timer? _debounceTimer;
    private bool _lastKnownActiveState;
    private bool _isInitialized;

    private const int DebounceDelayMs = 5000;

    public bool IsAnyoneActive
    {
        get
        {
            lock (_lock)
            {
                return HostIsActive || _activeClients.Any(c => c.IsActive);
            }
        }
    }

    public bool HostIsActive => !_activityMonitor.IsIdle;

    public IReadOnlyList<ClientInfo> ActiveClients
    {
        get
        {
            lock (_lock)
            {
                return _activeClients.Where(c => c.IsActive).ToList().AsReadOnly();
            }
        }
    }

    public event EventHandler<SystemStatusChangedEventArgs>? SystemStatusChanged;

    public StatusManager(IActivityMonitor activityMonitor, IPowerPlanManager powerPlanManager, INetworkServer networkServer)
    {
        _activityMonitor = activityMonitor ?? throw new ArgumentNullException(nameof(activityMonitor));
        _powerPlanManager = powerPlanManager ?? throw new ArgumentNullException(nameof(powerPlanManager));
        _networkServer = networkServer ?? throw new ArgumentNullException(nameof(networkServer));
    }

    public void Initialize()
    {
        if (_isInitialized)
            return;

        _activityMonitor.ActivityStateChanged += OnActivityStateChanged;
        _networkServer.ClientConnected += OnClientConnected;
        _networkServer.ClientDisconnected += OnClientDisconnected;
        _networkServer.ClientStatusReceived += OnClientStatusReceived;

        _debounceTimer = new System.Timers.Timer(DebounceDelayMs)
        {
            AutoReset = false,
            Enabled = false
        };
        _debounceTimer.Elapsed += OnDebounceTimerElapsed;

        _lastKnownActiveState = IsAnyoneActive;
        _isInitialized = true;
    }

    private void OnActivityStateChanged(object? sender, ActivityStateChangedEventArgs e)
    {
        UpdateStatus();
    }

    private void OnClientConnected(object? sender, ClientConnectedEventArgs e)
    {
        lock (_lock)
        {
            var existingClient = _activeClients.FirstOrDefault(c => c.ClientId == e.ClientInfo.ClientId);
            if (existingClient != null)
            {
                existingClient.IsActive = e.ClientInfo.IsActive;
                existingClient.LastHeartbeat = e.ClientInfo.LastHeartbeat;
                existingClient.IdleTime = e.ClientInfo.IdleTime;
            }
            else
            {
                _activeClients.Add(e.ClientInfo);
            }
        }
        UpdateStatus();
    }

    private void OnClientDisconnected(object? sender, ClientDisconnectedEventArgs e)
    {
        lock (_lock)
        {
            var client = _activeClients.FirstOrDefault(c => c.ClientId == e.ClientId);
            if (client != null)
            {
                _activeClients.Remove(client);
            }
        }
        UpdateStatus();
    }

    private void OnClientStatusReceived(object? sender, ClientStatusEventArgs e)
    {
        lock (_lock)
        {
            var client = _activeClients.FirstOrDefault(c => c.ClientId == e.ClientInfo.ClientId);
            if (client != null)
            {
                client.IsActive = e.ClientInfo.IsActive;
                client.LastHeartbeat = e.ClientInfo.LastHeartbeat;
                client.IdleTime = e.ClientInfo.IdleTime;
            }
        }
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        _debounceTimer?.Stop();
        _debounceTimer?.Start();
    }

    private async void OnDebounceTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        var currentActiveState = IsAnyoneActive;

        if (currentActiveState != _lastKnownActiveState)
        {
            _lastKnownActiveState = currentActiveState;

            var recommendedPlan = currentActiveState ? PowerPlanType.HighPerformance : PowerPlanType.PowerSaver;
            await _powerPlanManager.SetPowerPlanAsync(recommendedPlan);
        }

        OnSystemStatusChanged();
    }

    protected virtual void OnSystemStatusChanged()
    {
        var args = new SystemStatusChangedEventArgs(
            IsAnyoneActive,
            HostIsActive,
            ActiveClients,
            IsAnyoneActive ? PowerPlanType.HighPerformance : PowerPlanType.PowerSaver
        );
        SystemStatusChanged?.Invoke(this, args);
    }
}
