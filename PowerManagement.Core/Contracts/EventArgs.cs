using PowerManagement.Core.Models;

namespace PowerManagement.Core.Contracts;

public class ClientConnectedEventArgs : EventArgs
{
    public ClientInfo ClientInfo { get; }

    public ClientConnectedEventArgs(ClientInfo clientInfo)
    {
        ClientInfo = clientInfo;
    }
}

public class ClientDisconnectedEventArgs : EventArgs
{
    public string ClientId { get; }
    public string? Reason { get; }

    public ClientDisconnectedEventArgs(string clientId, string? reason = null)
    {
        ClientId = clientId;
        Reason = reason;
    }
}

public class ClientStatusEventArgs : EventArgs
{
    public ClientInfo ClientInfo { get; }

    public ClientStatusEventArgs(ClientInfo clientInfo)
    {
        ClientInfo = clientInfo;
    }
}

public class ConnectionStateChangedEventArgs : EventArgs
{
    public bool IsConnected { get; }
    public string? Message { get; }

    public ConnectionStateChangedEventArgs(bool isConnected, string? message = null)
    {
        IsConnected = isConnected;
        Message = message;
    }
}
