using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using PowerManagement.Core.Contracts;
using PowerManagement.Core.Models;

namespace PowerManagement.Core.Services;

public class NetworkClient : INetworkClient, IDisposable
{
    private const int DefaultPort = 9527;
    private const int ReconnectDelayMs = 5000;
    private const int HeartbeatIntervalMs = 5000;

    private TcpClient? _tcpClient;
    private NetworkStream? _stream;
    private CancellationTokenSource? _cancellationTokenSource;
    private string? _host;
    private int _port;
    private bool _isReconnecting;
    private IActivityMonitor? _activityMonitor;
    private readonly ClientInfo _clientInfo = new();

    public bool IsConnected => _tcpClient?.Connected ?? false;

    public event EventHandler<ConnectionStateChangedEventArgs>? ConnectionStateChanged;

    public async Task ConnectAsync(string host, int port = DefaultPort, IActivityMonitor? activityMonitor = null)
    {
        _host = host;
        _port = port;
        _activityMonitor = activityMonitor;

        _cancellationTokenSource = new CancellationTokenSource();

        await ConnectInternalAsync(_cancellationTokenSource.Token);
        _ = Task.Run(() => HeartbeatLoopAsync(_cancellationTokenSource.Token));
    }

    private async Task ConnectInternalAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                _tcpClient?.Dispose();
                _tcpClient = new TcpClient();

                await _tcpClient.ConnectAsync(_host!, _port, cancellationToken);
                _stream = _tcpClient.GetStream();

                await SendStatusAsync();
                OnConnectionStateChanged(true, "Connected to server");
                return;
            }
            catch (Exception ex)
            {
                OnConnectionStateChanged(false, $"Connection failed: {ex.Message}");

                if (!_isReconnecting)
                {
                    _ = Task.Run(() => ReconnectAsync(cancellationToken), cancellationToken);
                }
                return;
            }
        }
    }

    private async Task ReconnectAsync(CancellationToken cancellationToken)
    {
        _isReconnecting = true;

        while (!cancellationToken.IsCancellationRequested && !IsConnected)
        {
            try
            {
                await Task.Delay(ReconnectDelayMs, cancellationToken);

                _tcpClient?.Dispose();
                _tcpClient = new TcpClient();

                await _tcpClient.ConnectAsync(_host!, _port, cancellationToken);
                _stream = _tcpClient.GetStream();

                await SendStatusAsync();
                OnConnectionStateChanged(true, "Reconnected to server");
                _isReconnecting = false;
                return;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
            }
        }

        _isReconnecting = false;
    }

    public async Task DisconnectAsync()
    {
        if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
        {
            _cancellationTokenSource.Cancel();
        }

        try
        {
            if (IsConnected && _stream != null)
            {
                var disconnectMessage = new NetworkMessage
                {
                    Type = MessageType.Disconnect,
                    Timestamp = DateTime.Now
                };
                await SendMessageAsync(disconnectMessage);
            }
        }
        catch
        {
        }

        _stream?.Dispose();
        _tcpClient?.Dispose();
        _stream = null;
        _tcpClient = null;

        OnConnectionStateChanged(false, "Disconnected");
    }

    public async Task SendStatusAsync()
    {
        if (!IsConnected || _stream == null)
            return;

        _clientInfo.IsActive = _activityMonitor?.IsIdle == false;
        _clientInfo.IdleTime = _activityMonitor?.IdleTime ?? TimeSpan.Zero;
        _clientInfo.LastHeartbeat = DateTime.Now;

        var message = new NetworkMessage
        {
            Type = MessageType.StatusUpdate,
            Payload = JsonSerializer.Serialize(_clientInfo),
            Timestamp = DateTime.Now
        };

        await SendMessageAsync(message);
    }

    private async Task SendMessageAsync(NetworkMessage message)
    {
        if (_stream == null)
            return;

        try
        {
            var json = JsonSerializer.Serialize(message);
            var bytes = Encoding.UTF8.GetBytes(json);
            var lengthBytes = BitConverter.GetBytes(bytes.Length);

            await _stream.WriteAsync(lengthBytes, 0, lengthBytes.Length);
            await _stream.WriteAsync(bytes, 0, bytes.Length);
            await _stream.FlushAsync();
        }
        catch
        {
            OnConnectionStateChanged(false, "Send failed");
            _ = Task.Run(() => ReconnectAsync(_cancellationTokenSource?.Token ?? CancellationToken.None));
        }
    }

    private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(HeartbeatIntervalMs, cancellationToken);

                if (IsConnected)
                {
                    await SendStatusAsync();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
            }
        }
    }

    protected virtual void OnConnectionStateChanged(bool isConnected, string? message = null)
    {
        ConnectionStateChanged?.Invoke(this, new ConnectionStateChangedEventArgs(isConnected, message));
    }

    public void Dispose()
    {
        DisconnectAsync().GetAwaiter().GetResult();
        _cancellationTokenSource?.Dispose();
        GC.SuppressFinalize(this);
    }
}
