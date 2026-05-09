using System.ComponentModel;
using System.Windows;

namespace PowerManagement.Host;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }

    private void Window_StateChanged(object sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
        }
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        ((App)System.Windows.Application.Current).ShowSettings();
    }
}
