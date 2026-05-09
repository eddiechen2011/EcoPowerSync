using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Hardcodet.Wpf.TaskbarNotification;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;
using PowerManagement.Core.Services;
using PowerManagement.Client.ViewModels;
using PowerManagement.Client.Views;

namespace PowerManagement.Client;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;
    private IConfigService? _configService;
    private MainWindow? _mainWindow;
    private TaskbarIcon? _notifyIcon;

    public App()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IActivityMonitor, ActivityMonitor>();
        services.AddSingleton<INetworkClient, NetworkClient>();
        services.AddSingleton<IConfigService, ConfigService>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<MainWindowViewModel>();
    }

    public void ShowSettings()
    {
        if (_mainWindow == null || _configService == null) return;

        var config = new AppConfig();
        _configService.Config.CopyTo(config);
        var settingsWindow = new SettingsWindow(config);
        settingsWindow.Owner = _mainWindow;

        if (settingsWindow.ShowDialog() == true)
        {
            var oldServerAddress = _configService.Config.ServerAddress;
            var oldPort = _configService.Config.Port;
            config.CopyTo(_configService.Config);
            _ = _configService.SaveAsync();

            var viewModel = _serviceProvider?.GetService<MainWindowViewModel>();
            viewModel?.ApplyConfig(_configService.Config);

            bool needReconnect = config.ServerAddress != oldServerAddress || config.Port != oldPort;

            if (needReconnect && viewModel?.IsConnected == true)
            {
                var result = MessageBox.Show(
                    "服务器地址或端口已更改。是否立即重新连接？",
                    "需要重新连接",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    viewModel.ReconnectCommand?.Execute(null);
                }
            }
            else
            {
                MessageBox.Show("设置已保存并已应用。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            _configService = _serviceProvider!.GetRequiredService<IConfigService>();
            await _configService.LoadAsync();

            _mainWindow = _serviceProvider!.GetRequiredService<MainWindow>();
            var viewModel = _serviceProvider!.GetRequiredService<MainWindowViewModel>();

            _mainWindow.DataContext = viewModel;
            _mainWindow.Closing += (s, args) =>
            {
                if (_configService.Config.MinimizeToTray)
                {
                    args.Cancel = true;
                    _mainWindow!.Hide();
                }
            };

            if (_configService.Config.StartMinimized)
            {
                _mainWindow.Hide();
            }
            else
            {
                _mainWindow.Show();
            }

            InitializeNotifyIcon();
            await viewModel.InitializeAsync(_configService.Config);
        }
        catch (Exception ex)
        {
            File.WriteAllText("error.log", $"Startup Error: {ex}\n{ex.StackTrace}");
            MessageBox.Show($"启动错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    private void InitializeNotifyIcon()
    {
        _notifyIcon = new TaskbarIcon();
        
        try
        {
            string assemblyPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(assemblyPath) && File.Exists(assemblyPath))
            {
                _notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(assemblyPath);
            }
        }
        catch { }
        
        if (_notifyIcon.Icon == null)
        {
            _notifyIcon.Icon = new Icon(SystemIcons.Application, 40, 40);
        }
        
        _notifyIcon.ToolTipText = "电源管理客户端";

        var contextMenu = new ContextMenu();
        var showItem = new MenuItem { Header = "显示窗口" };
        showItem.Click += (s, e) => _mainWindow?.Show();
        contextMenu.Items.Add(showItem);

        var settingsItem = new MenuItem { Header = "设置" };
        settingsItem.Click += (s, e) => ShowSettings();
        contextMenu.Items.Add(settingsItem);

        var separator = new Separator();
        contextMenu.Items.Add(separator);

        var exitItem = new MenuItem { Header = "退出" };
        exitItem.Click += (s, e) => Shutdown();
        contextMenu.Items.Add(exitItem);

        _notifyIcon.ContextMenu = contextMenu;
        _notifyIcon.TrayMouseDoubleClick += (s, e) => _mainWindow?.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _notifyIcon?.Dispose();

        var viewModel = _serviceProvider?.GetService<MainWindowViewModel>();
        viewModel?.Dispose();

        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
