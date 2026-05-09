using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;
using PowerManagement.Core.Services;
using PowerManagement.Host.ViewModels;
using PowerManagement.Host.Views;

namespace PowerManagement.Host;

public partial class App : System.Windows.Application
{
    public IServiceProvider Services { get; }
    private IConfigService? _configService;

    private MainWindow? _mainWindow;

    public App()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<INetworkServer, NetworkServer>();
        services.AddSingleton<IPowerPlanManager, PowerPlanManager>();
        services.AddSingleton<IActivityMonitor, ActivityMonitor>();
        services.AddSingleton<IConfigService, ConfigService>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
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
            var oldPort = _configService.Config.Port;
            config.CopyTo(_configService.Config);
            _ = _configService.SaveAsync();

            var viewModel = Services.GetService<MainWindowViewModel>();
            viewModel?.ApplyConfig(_configService.Config);

            bool needRestartServer = config.Port != oldPort || config.HeartbeatIntervalSeconds != viewModel?.Config.HeartbeatIntervalSeconds;

            if (needRestartServer)
            {
                MessageBox.Show("设置已保存。端口更改需要重启服务才能生效。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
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
            _configService = Services.GetRequiredService<IConfigService>();
            await _configService.LoadAsync();

            _mainWindow = Services.GetRequiredService<MainWindow>();
            var viewModel = Services.GetRequiredService<MainWindowViewModel>();
            _mainWindow.DataContext = viewModel;
            await viewModel.InitializeAsync(_configService.Config);

            _mainWindow.Show();
        }
        catch (Exception ex)
        {
            File.WriteAllText("error.log", $"Startup Error: {ex}\n{ex.StackTrace}");
            MessageBox.Show($"启动错误: {ex.Message}\n\n{ex.StackTrace}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
