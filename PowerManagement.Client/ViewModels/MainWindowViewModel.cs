using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace PowerManagement.Client.ViewModels;

public class MainWindowViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly IActivityMonitor _activityMonitor;
    private readonly INetworkClient _networkClient;
    private readonly IConfigService _configService;

    private string _connectionStatus = "未连接";
    private string _serverAddress = "127.0.0.1:9527";
    private bool _isConnected;
    private string _localStatus = "活动";
    private TimeSpan _idleTime;
    private bool _isConnecting;
    private Brush _connectionStatusColor = Brushes.Red;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? ConnectionSucceeded;
    public event EventHandler<string>? ConnectionFailed;

    public AppConfig Config => _configService.Config;

    public string ConnectionStatus
    {
        get => _connectionStatus;
        set { _connectionStatus = value; OnPropertyChanged(); }
    }

    public Brush ConnectionStatusColor
    {
        get => _connectionStatusColor;
        set { _connectionStatusColor = value; OnPropertyChanged(); }
    }

    public string ServerAddress
    {
        get => _serverAddress;
        set { _serverAddress = value; OnPropertyChanged(); }
    }

    public bool IsConnected
    {
        get => _isConnected;
        set
        {
            _isConnected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsDisconnected));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsDisconnected => !IsConnected;

    public string LocalStatus
    {
        get => _localStatus;
        set { _localStatus = value; OnPropertyChanged(); }
    }

    public TimeSpan IdleTimeDisplay
    {
        get => _idleTime;
        set { _idleTime = value; OnPropertyChanged(); }
    }

    public bool IsConnecting
    {
        get => _isConnecting;
        set
        {
            _isConnecting = value;
            OnPropertyChanged();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public ICommand ConnectCommand { get; }
    public ICommand DisconnectCommand { get; }
    public ICommand? ReconnectCommand { get; private set; }
    public ICommand SaveSettingsCommand { get; }

    public MainWindowViewModel(
        IActivityMonitor activityMonitor,
        INetworkClient networkClient,
        IConfigService configService)
    {
        _activityMonitor = activityMonitor;
        _networkClient = networkClient;
        _configService = configService;

        ConnectCommand = new RelayCommand(async _ => await ConnectAsync(), _ => !IsConnected && !IsConnecting);
        DisconnectCommand = new RelayCommand(async _ => await DisconnectAsync(), _ => IsConnected);
        ReconnectCommand = new RelayCommand(async _ => await ReconnectAsync());
        SaveSettingsCommand = new RelayCommand(async _ => await SaveSettingsAsync());

        _networkClient.ConnectionStateChanged += OnConnectionStateChanged;
        _activityMonitor.ActivityStateChanged += OnActivityStateChanged;
    }

    public async Task InitializeAsync(AppConfig? config = null)
    {
        if (config != null)
        {
            config.CopyTo(_configService.Config);
        }
        else
        {
            await _configService.LoadAsync();
        }

        if (!string.IsNullOrWhiteSpace(_configService.Config.ServerAddress))
        {
            ServerAddress = _configService.Config.ServerAddress;
        }

        _activityMonitor.UpdateThreshold(TimeSpan.FromSeconds(_configService.Config.IdleThresholdSeconds));
        _activityMonitor.Start();

        if (_configService.Config.AutoConnect)
        {
            await ConnectAsync();
        }
    }

    public void ApplyConfig(AppConfig config)
    {
        ServerAddress = config.ServerAddress;
        _activityMonitor?.UpdateThreshold(TimeSpan.FromSeconds(config.IdleThresholdSeconds));
        _activityMonitor?.Start();
    }

    private async Task ConnectAsync()
    {
        try
        {
            IsConnecting = true;
            ConnectionStatus = "正在连接...";

            var parts = ServerAddress.Split(':');
            var host = parts[0];
            var port = parts.Length > 1 && int.TryParse(parts[1], out var p) ? p : 9527;

            await _networkClient.ConnectAsync(host, port, _activityMonitor);
        }
        catch (Exception ex)
        {
            ConnectionStatus = $"连接失败: {ex.Message}";
            ConnectionStatusColor = Brushes.Red;
            ConnectionFailed?.Invoke(this, ex.Message);
        }
        finally
        {
            IsConnecting = false;
        }
    }

    private async Task ReconnectAsync()
    {
        await DisconnectAsync();
        await Task.Delay(500);
        await ConnectAsync();
    }

    private async Task DisconnectAsync()
    {
        await _networkClient.DisconnectAsync();
        ConnectionStatus = "已断开";
        ConnectionStatusColor = Brushes.Red;
    }

    private async Task SaveSettingsAsync()
    {
        _configService.Config.ServerAddress = ServerAddress;
        await _configService.SaveAsync();
    }

    private void OnConnectionStateChanged(object? sender, ConnectionStateChangedEventArgs e)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = e.IsConnected;
            ConnectionStatus = e.IsConnected ? "已连接" : $"未连接 ({e.Message})";
            ConnectionStatusColor = e.IsConnected ? Brushes.Green : Brushes.Red;

            if (e.IsConnected)
            {
                ConnectionSucceeded?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    private void OnActivityStateChanged(object? sender, ActivityStateChangedEventArgs e)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            LocalStatus = e.IsIdle ? "空闲" : "活动";
            IdleTimeDisplay = e.IdleTime;
        });
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        _activityMonitor.Stop();
        _networkClient.DisconnectAsync().GetAwaiter().GetResult();
    }
}

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
}
