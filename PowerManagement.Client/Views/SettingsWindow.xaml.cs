using System.Windows;
using System.Windows.Controls;
using PowerManagement.Core.Models;

namespace PowerManagement.Client.Views;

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
        txtServerAddress.Text = Config.ServerAddress;
        txtPort.Text = Config.Port.ToString();
        chkAutoConnect.IsChecked = Config.AutoConnect;
        chkShowNotifications.IsChecked = Config.ShowNotifications;
        txtIdleThreshold.Text = Config.IdleThresholdSeconds.ToString();
        chkStartWithWindows.IsChecked = Config.StartWithWindows;
        chkMinimizeToTray.IsChecked = Config.MinimizeToTray;
        chkStartMinimized.IsChecked = Config.StartMinimized;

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
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtServerAddress.Text))
        {
            MessageBox.Show("请输入服务器地址", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(txtPort.Text, out int port) || port <= 0 || port > 65535)
        {
            MessageBox.Show("请输入有效的端口号 (1-65535)", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Config.ServerAddress = txtServerAddress.Text.Trim();
        Config.Port = port;
        Config.AutoConnect = chkAutoConnect.IsChecked ?? true;
        Config.ShowNotifications = chkShowNotifications.IsChecked ?? true;

        if (!int.TryParse(txtIdleThreshold.Text, out int idleSeconds) || idleSeconds < 1 || idleSeconds > 86400)
        {
            MessageBox.Show("请输入有效的空闲阈值 (1-86400秒)", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Config.IdleThresholdSeconds = idleSeconds;
        Config.StartWithWindows = chkStartWithWindows.IsChecked ?? false;
        Config.MinimizeToTray = chkMinimizeToTray.IsChecked ?? true;
        Config.StartMinimized = chkStartMinimized.IsChecked ?? false;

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
