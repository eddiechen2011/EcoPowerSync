using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;

namespace PowerManagement.Host.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly INetworkServer _networkServer;
    private readonly IPowerPlanManager _powerPlanManager;
    private readonly IActivityMonitor _activityMonitor;
    private bool _isManagingPowerPlans;

    [ObservableProperty]
    private AppConfig _config = new();

    [ObservableProperty]
    private string _currentPowerPlan = "高性能";

    [ObservableProperty]
    private string _systemStatus = "系统空闲";

    [ObservableProperty]
    private string _statusIcon = "😴";

    [ObservableProperty]
    private bool _isServerRunning;

    [ObservableProperty]
    private string _localStatus = "空闲";

    [ObservableProperty]
    private string _localIdleTime = "(00:00)";

    public int ConnectedClientCount => _networkServer.ConnectedClientCount;

    public ObservableCollection<ClientInfo> ConnectedClients { get; } = new();

    public IAsyncRelayCommand StartCommand { get; }
    public IAsyncRelayCommand StopCommand { get; }

    public MainWindowViewModel(
        INetworkServer networkServer,
        IPowerPlanManager powerPlanManager,
        IActivityMonitor activityMonitor)
    {
        _networkServer = networkServer;
        _powerPlanManager = powerPlanManager;
        _activityMonitor = activityMonitor;

        StartCommand = new AsyncRelayCommand(StartServerAsync, () => !IsServerRunning);
        StopCommand = new AsyncRelayCommand(StopServerAsync, () => IsServerRunning);

        _networkServer.ClientConnected += OnClientConnected;
        _networkServer.ClientDisconnected += OnClientDisconnected;
        _networkServer.ClientStatusReceived += OnClientStatusReceived;
        _powerPlanManager.PowerPlanChanged += OnPowerPlanChanged;
        _activityMonitor.ActivityStateChanged += OnLocalActivityStateChanged;
    }

    public async Task InitializeAsync(AppConfig config)
    {
        Config = config;
        await _powerPlanManager.InitializeAsync();

        _activityMonitor.SetEnabled(false);
        _activityMonitor.UpdateThreshold(TimeSpan.FromSeconds(config.LocalIdleThresholdSeconds));

        CurrentPowerPlan = GetPowerPlanName(_powerPlanManager.CurrentPlan);
        UpdateSystemStatus();
        UpdateLocalStatus();
        OnPropertyChanged(nameof(ConnectedClientCount));
    }

    public void ApplyConfig(AppConfig config)
    {
        Config = config;
        _activityMonitor.SetEnabled(config.EnableLocalActivityDetection);
        _activityMonitor.UpdateThreshold(TimeSpan.FromSeconds(config.LocalIdleThresholdSeconds));
        UpdateLocalStatus();
    }

    private async Task StartServerAsync()
    {
        try
        {
            var port = Config.Port > 0 ? Config.Port : 9527;
            await _networkServer.StartAsync(port);
            IsServerRunning = true;
            _isManagingPowerPlans = true;

            if (Config.EnableLocalActivityDetection)
            {
                _activityMonitor.SetEnabled(true);
                _activityMonitor.Start();
            }

            SystemStatus = "等待连接";
            StatusIcon = "⏳";
            UpdateSystemStatus();
            UpdateLocalStatus();
            NotifyCommandsChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"启动服务失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task StopServerAsync()
    {
        try
        {
            _isManagingPowerPlans = false;
            _activityMonitor.SetEnabled(false);
            _activityMonitor.Stop();

            await _networkServer.StopAsync();
            IsServerRunning = false;
            ConnectedClients.Clear();
            SystemStatus = "服务已停止";
            StatusIcon = "🔴";
            LocalStatus = "空闲";
            LocalIdleTime = "(00:00)";
            OnPropertyChanged(nameof(ConnectedClientCount));
            NotifyCommandsChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"停止服务失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnClientConnected(object? sender, ClientConnectedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ConnectedClients.Add(e.ClientInfo);
            OnPropertyChanged(nameof(ConnectedClientCount));
            UpdateSystemStatus();
            CheckAndSwitchPowerPlan();
        });
    }

    private void OnClientDisconnected(object? sender, ClientDisconnectedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var client = ConnectedClients.FirstOrDefault(c => c.ClientId == e.ClientId);
            if (client != null)
            {
                ConnectedClients.Remove(client);
            }
            OnPropertyChanged(nameof(ConnectedClientCount));
            UpdateSystemStatus();
            CheckAndSwitchPowerPlan();
        });
    }

    private void OnClientStatusReceived(object? sender, ClientStatusEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var client = ConnectedClients.FirstOrDefault(c => c.ClientId == e.ClientInfo.ClientId);
            if (client != null)
            {
                var index = ConnectedClients.IndexOf(client);
                ConnectedClients[index] = e.ClientInfo;
            }
            UpdateSystemStatus();
            CheckAndSwitchPowerPlan();
        });
    }

    private void OnLocalActivityStateChanged(object? sender, ActivityStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            UpdateLocalStatus();
            UpdateSystemStatus();
            CheckAndSwitchPowerPlan();
        });
    }

    private void UpdateLocalStatus()
    {
        if (!Config.EnableLocalActivityDetection)
        {
            LocalStatus = "未启用";
            LocalIdleTime = "";
        }
        else
        {
            LocalStatus = _activityMonitor.IsIdle ? "空闲" : "活动";
            LocalIdleTime = $"({_activityMonitor.IdleTime:mm\\:ss})";
        }
    }

    private void OnPowerPlanChanged(object? sender, PowerPlanChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            CurrentPowerPlan = GetPowerPlanName(e.NewPlan);
        });
    }

    private void UpdateSystemStatus()
    {
        bool localIsActive = Config.EnableLocalActivityDetection && !_activityMonitor.IsIdle;

        if (!IsServerRunning)
        {
            SystemStatus = "服务已停止";
            StatusIcon = "🔴";
        }
        else if (localIsActive)
        {
            SystemStatus = "本机活动";
            StatusIcon = "🟢";
        }
        else if (ConnectedClients.Any(c => c.IsActive))
        {
            SystemStatus = "分机活动";
            StatusIcon = "🟡";
        }
        else if (ConnectedClientCount == 0)
        {
            SystemStatus = "无连接";
            StatusIcon = "⏳";
        }
        else
        {
            SystemStatus = "全部空闲";
            StatusIcon = "😴";
        }
    }

    private async void CheckAndSwitchPowerPlan()
    {
        if (!_isManagingPowerPlans) return;

        bool localIsActive = Config.EnableLocalActivityDetection && !_activityMonitor.IsIdle;

        if (localIsActive)
        {
            if (_powerPlanManager.CurrentPlan != Config.ActivePowerPlan)
            {
                await _powerPlanManager.SetPowerPlanAsync(Config.ActivePowerPlan);
                CurrentPowerPlan = GetPowerPlanName(Config.ActivePowerPlan);
            }
        }
        else
        {
            bool anyClientActive = ConnectedClients.Any(c => c.IsActive);
            var targetPlan = anyClientActive ? Config.ActivePowerPlan : Config.IdlePowerPlan;

            if (_powerPlanManager.CurrentPlan != targetPlan)
            {
                await _powerPlanManager.SetPowerPlanAsync(targetPlan);
                CurrentPowerPlan = GetPowerPlanName(targetPlan);
            }
        }
    }

    private static string GetPowerPlanName(PowerPlanType plan)
    {
        return plan switch
        {
            PowerPlanType.HighPerformance => "高性能",
            PowerPlanType.Balanced => "平衡",
            PowerPlanType.PowerSaver => "节能",
            _ => "未知"
        };
    }

    private void NotifyCommandsChanged()
    {
        StartCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();
    }
}
