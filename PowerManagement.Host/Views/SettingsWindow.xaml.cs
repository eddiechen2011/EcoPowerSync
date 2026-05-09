using System.Windows;
using System.Windows.Controls;
using PowerManagement.Core.Models;

namespace PowerManagement.Host.Views;

public partial class SettingsWindow : Window
{
    public AppConfig Config { get; private set; }

    public SettingsWindow(AppConfig config)
    {
        InitializeComponent();
        Config = config;
        LoadSettings();
    }

    private void LoadSettings()
    {
        txtPort.Text = Config.Port.ToString();
        txtHeartbeatInterval.Text = Config.HeartbeatIntervalSeconds.ToString();
        txtHeartbeatTimeout.Text = Config.HeartbeatTimeoutSeconds.ToString();
        txtIdleThreshold.Text = Config.IdleThresholdSeconds.ToString();
        txtLocalIdleThreshold.Text = Config.LocalIdleThresholdSeconds.ToString();
        chkEnableLocalActivityDetection.IsChecked = Config.EnableLocalActivityDetection;
        chkStartWithWindows.IsChecked = Config.StartWithWindows;
        chkMinimizeToTray.IsChecked = Config.MinimizeToTray;
        chkShowNotifications.IsChecked = Config.ShowNotifications;

        string targetTag = Config.ActivitySensitivity switch
        {
            ActivitySensitivity.High => "High",
            ActivitySensitivity.Low => "Low",
            _ => "Medium"
        };

        for (int i = 0; i < cmbSensitivity.Items.Count; i++)
        {
            if (cmbSensitivity.Items[i] is ComboBoxItem item && item.Tag?.ToString() == targetTag)
            {
                cmbSensitivity.SelectedIndex = i;
                break;
            }
        }

        var powerPlans = new[]
        {
            new { Name = "高性能", Value = PowerPlanType.HighPerformance },
            new { Name = "平衡", Value = PowerPlanType.Balanced },
            new { Name = "节能", Value = PowerPlanType.PowerSaver }
        };

        cmbActivePowerPlan.ItemsSource = powerPlans;
        cmbActivePowerPlan.DisplayMemberPath = "Name";
        cmbActivePowerPlan.SelectedValuePath = "Value";
        cmbActivePowerPlan.SelectedValue = Config.ActivePowerPlan;

        cmbIdlePowerPlan.ItemsSource = powerPlans;
        cmbIdlePowerPlan.DisplayMemberPath = "Name";
        cmbIdlePowerPlan.SelectedValuePath = "Value";
        cmbIdlePowerPlan.SelectedValue = Config.IdlePowerPlan;
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(txtPort.Text, out int port) || port <= 0 || port > 65535)
        {
            MessageBox.Show("请输入有效的端口号 (1-65535)", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(txtHeartbeatInterval.Text, out int interval) || interval <= 0)
        {
            MessageBox.Show("请输入有效的心跳间隔 (秒)", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(txtHeartbeatTimeout.Text, out int timeout) || timeout <= 0)
        {
            MessageBox.Show("请输入有效的心跳超时 (秒)", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(txtIdleThreshold.Text, out int idleSeconds) || idleSeconds < 1 || idleSeconds > 86400)
        {
            MessageBox.Show("请输入有效的分机空闲阈值 (1-86400秒)", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(txtLocalIdleThreshold.Text, out int localIdleSeconds) || localIdleSeconds < 1 || localIdleSeconds > 86400)
        {
            MessageBox.Show("请输入有效的本机空闲阈值 (1-86400秒)", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Config.Port = port;
        Config.HeartbeatIntervalSeconds = interval;
        Config.HeartbeatTimeoutSeconds = timeout;
        Config.IdleThresholdSeconds = idleSeconds;
        Config.LocalIdleThresholdSeconds = localIdleSeconds;
        Config.EnableLocalActivityDetection = chkEnableLocalActivityDetection.IsChecked ?? true;
        Config.ActivePowerPlan = (PowerPlanType)cmbActivePowerPlan.SelectedValue;
        Config.IdlePowerPlan = (PowerPlanType)cmbIdlePowerPlan.SelectedValue;
        Config.StartWithWindows = chkStartWithWindows.IsChecked ?? false;
        Config.MinimizeToTray = chkMinimizeToTray.IsChecked ?? true;
        Config.ShowNotifications = chkShowNotifications.IsChecked ?? true;

        if (cmbSensitivity.SelectedItem is ComboBoxItem selectedItem)
        {
            Config.ActivitySensitivity = selectedItem.Tag?.ToString() switch
            {
                "High" => ActivitySensitivity.High,
                "Low" => ActivitySensitivity.Low,
                _ => ActivitySensitivity.Medium
            };
        }

        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
