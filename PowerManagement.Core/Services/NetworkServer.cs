using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;

namespace PowerManagement.Core.Services;

public class NetworkServer : INetworkServer, IDisposable
{
    private const int DefaultPort = 9527;
    private const int HeartbeatTimeoutSeconds = 30;

    private TcpListener? _listener;
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly Dictionary<string, ClientConnection> _clients = new();
    private readonly object _clientsLock = new();
    private bool _isRunning;

    public event EventHandler<ClientConnectedEventArgs>? ClientConnected;
    public event EventHandler<ClientDisconnectedEventArgs>? ClientDisconnected;
    public event EventHandler<ClientStatusEventArgs>? ClientStatusReceived;

    public int ConnectedClientCount
    {
        get
        {
            lock (_clientsLock)
            {
                return _clients.Count;
            }
        }
    }

    public async Task StartAsync(int port = DefaultPort)
    {
        if (_isRunning)
            return;

        _cancellationTokenSource = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        _isRunning = true;

        _ = Task.Run(() => MonitorHeartbeatsAsync(_cancellationTokenSource.Token));
        _ = Task.Run(() => AcceptClientsAsync(_cancellationTokenSource.Token));
    }

    public async Task StopAsync()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        _cancellationTokenSource?.Cancel();

        List<string> clientIds;
        lock (_clientsLock)
        {
            clientIds = _clients.Keys.ToList();
            _clients.Clear();
        }

        foreach (var clientId in clientIds)
        {
            OnClientDisconnected(clientId, "Server stopped");
        }

        _listener?.Stop();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
        _listener = null;
    }

    private async Task AcceptClientsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _listener != null)
        {
            try
            {
                var tcpClient = await _listener.AcceptTcpClientAsync(cancellationToken);
                var clientConnection = new ClientConnection(tcpClient);

                _ = Task.Run(() => HandleClientAsync(clientConnection, cancellationToken), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
            }
        }
    }

    private async Task HandleClientAsync(ClientConnection clientConnection, CancellationToken cancellationToken)
    {
        string? clientId = null;
        bool isNewClient = false;

        try
        {
            while (!cancellationToken.IsCancellationRequested && clientConnection.IsConnected)
            {
                var message = await clientConnection.ReceiveMessageAsync(cancellationToken);
                if (message == null)
                    break;

                var clientInfo = DeserializePayload<ClientInfo>(message.Payload);
                if (clientInfo == null)
                    continue;

                lock (_clientsLock)
                {
                    if (!_clients.ContainsKey(clientInfo.ClientId))
                    {
                        _clients[clientInfo.ClientId] = clientConnection;
                        clientConnection.ClientInfo = clientInfo;
                        clientId = clientInfo.ClientId;
                        isNewClient = true;
                    }
                    else
                    {
                        _clients[clientInfo.ClientId].ClientInfo = clientInfo;
                        clientId = clientInfo.ClientId;
                        isNewClient = false;
                    }

                    clientInfo.LastHeartbeat = DateTime.Now;
                }

                switch (message.Type)
                {
                    case MessageType.Connect:
                    case MessageType.StatusUpdate:
                    case MessageType.Heartbeat:
                        if (isNewClient)
                        {
                            OnClientConnected(clientInfo);
                        }
                        OnClientStatusReceived(clientInfo);
                        break;
                    case MessageType.Disconnect:
                        return;
                }
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            if (clientId != null)
            {
                lock (_clientsLock)
                {
                    _clients.Remove(clientId);
                }
                OnClientDisconnected(clientId, "Connection closed");
            }
            clientConnection.Dispose();
        }
    }

    private async Task MonitorHeartbeatsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(5000, cancellationToken);

            var now = DateTime.Now;
            List<string> timeoutClientIds = new();

            lock (_clientsLock)
            {
                foreach (var kvp in _clients)
                {
                    if (kvp.Value.ClientInfo != null)
                    {
                        var elapsed = now - kvp.Value.ClientInfo.LastHeartbeat;
                        if (elapsed.TotalSeconds > HeartbeatTimeoutSeconds)
                        {
                            timeoutClientIds.Add(kvp.Key);
                        }
                    }
                }
            }

            foreach (var clientId in timeoutClientIds)
            {
                lock (_clientsLock)
                {
                    _clients.Remove(clientId);
                }
                OnClientDisconnected(clientId, "Heartbeat timeout");
            }
        }
    }

    private static T? DeserializePayload<T>(string? payload)
    {
        if (string.IsNullOrEmpty(payload))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(payload);
        }
        catch
        {
            return default;
        }
    }

    protected virtual void OnClientConnected(ClientInfo clientInfo)
    {
        ClientConnected?.Invoke(this, new ClientConnectedEventArgs(clientInfo));
    }

    protected virtual void OnClientDisconnected(string clientId, string? reason = null)
    {
        ClientDisconnected?.Invoke(this, new ClientDisconnectedEventArgs(clientId, reason));
    }

    protected virtual void OnClientStatusReceived(ClientInfo clientInfo)
    {
        ClientStatusReceived?.Invoke(this, new ClientStatusEventArgs(clientInfo));
    }

    public void Dispose()
    {
        StopAsync().GetAwaiter().GetResult();
        GC.SuppressFinalize(this);
    }

    private class ClientConnection : IDisposable
    {
        private readonly TcpClient _tcpClient;
        private readonly NetworkStream _stream;
        private readonly byte[] _lengthBuffer = new byte[4];
        public ClientInfo? ClientInfo { get; set; }

        public bool IsConnected => _tcpClient.Connected;

        public ClientConnection(TcpClient tcpClient)
        {
            _tcpClient = tcpClient;
            _stream = tcpClient.GetStream();
        }

        public async Task<NetworkMessage?> ReceiveMessageAsync(CancellationToken cancellationToken)
        {
            try
            {
                var bytesRead = await _stream.ReadAsync(_lengthBuffer, cancellationToken);
                if (bytesRead < 4)
                    return null;

                var length = BitConverter.ToInt32(_lengthBuffer, 0);
                if (length <= 0 || length > 1024 * 1024)
                    return null;

                var messageBuffer = new byte[length];
                bytesRead = await _stream.ReadAsync(messageBuffer, cancellationToken);
                if (bytesRead < length)
                    return null;

                var json = System.Text.Encoding.UTF8.GetString(messageBuffer);
                return JsonSerializer.Deserialize<NetworkMessage>(json);
            }
            catch
            {
                return null;
            }
        }

        public void Dispose()
        {
            _stream?.Dispose();
            _tcpClient?.Dispose();
        }
    }
}
