using PowerManagement.Core.Models;

namespace PowerManagement.Core.Contracts;

public interface INetworkServer
{
    event EventHandler<ClientConnectedEventArgs>? ClientConnected;
    event EventHandler<ClientDisconnectedEventArgs>? ClientDisconnected;
    event EventHandler<ClientStatusEventArgs>? ClientStatusReceived;
    Task StartAsync(int port);
    Task StopAsync();
    int ConnectedClientCount { get; }
}
