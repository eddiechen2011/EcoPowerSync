namespace PowerManagement.Core.Contracts;

public interface INetworkClient
{
    bool IsConnected { get; }
    event EventHandler<ConnectionStateChangedEventArgs>? ConnectionStateChanged;
    Task ConnectAsync(string host, int port, IActivityMonitor? activityMonitor = null);
    Task DisconnectAsync();
    Task SendStatusAsync();
}
