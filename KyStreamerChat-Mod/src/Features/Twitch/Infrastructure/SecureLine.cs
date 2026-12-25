// SecureLine.cs - an encrypted connection to a server.

using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using KydlCore.Common;

namespace KyStreamerChat.Features.Twitch.Infrastructure;

/// <summary>An encrypted connection to a server; ending it ends everything that belongs to it.</summary>
internal sealed class SecureLine : IDisposable
{
    private readonly TcpClient _client;

    private SecureLine(TcpClient client, Stream stream)
    {
        _client = client;
        Stream = stream;
        RuleLog.Verbose($"SecureLine: connected={client.Connected}");
    }

    internal Stream Stream { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        RuleLog.Verbose($"SecureLine.Dispose: was connected={_client.Connected}");
        Stream.Dispose();
        _client.Dispose();
    }

    /// Runs in the background: everything here may wait for the network.
    internal static SecureLine Connect(string host, int port)
    {
        var client = new TcpClient();
        try
        {
            client.Connect(host, port);
            var secure = new SslStream(client.GetStream(), false);
            secure.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);
            RuleLog.Verbose($"SecureLine.Connect: {host}:{port}, protocol={secure.SslProtocol}");
            return new SecureLine(client, secure);
        }
        catch (Exception ex) when (ex is IOException or SocketException or AuthenticationException)
        {
            RuleLog.Verbose($"SecureLine.Connect: failed - {ex.GetType().FullName}: {ex.Message}");
            client.Dispose();
            throw;
        }
    }
}
