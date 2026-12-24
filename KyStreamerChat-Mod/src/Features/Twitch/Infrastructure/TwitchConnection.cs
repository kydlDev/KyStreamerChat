// TwitchConnection.cs - the encrypted, read-only connection to the Twitch chat, without a login.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading.Tasks;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Core;

namespace KyStreamerChat.Features.Twitch.Infrastructure;

/// <summary>
///     The encrypted connection to the Twitch chat, without a login (Twitch lets a guest read). The waiting is done by
///     tasks in the background; Tick only looks whether one has finished, so the game never waits for the network.
/// </summary>
internal sealed class TwitchConnection
{
    private const string Host = "irc.chat.twitch.tv";
    private const int Port = 6697;
    private const int BufferBytes = 16384;
    private const int MostReadsPerFrame = 4;
    private readonly List<string> _arrived = new();
    private readonly byte[] _buffer = new byte[BufferBytes];
    private readonly LineBuffer _lines = new();
    private readonly StringBuilder _toSend = new();
    private Task<Stream> _opening;
    private Task<int> _reading;
    private Stream _stream;
    private Task _writing;

    internal ConnectionState State { get; private set; }

    /// Why the connection failed; empty while it works.
    internal string Problem { get; private set; } = "";

    /// Starts to connect. Returns whether the background work is running.
    internal bool Open()
    {
        Close();
        State = ConnectionState.Opening;
        Problem = "";
        _opening = Task.Run(() => Connect(Host, Port));
        ModLog.State("twitch connection", "closed", "opening", $"{Host}:{Port}");
        return State == ConnectionState.Opening;
    }

    /// Ends the connection. Returns whether there was one.
    internal bool Close()
    {
        bool had = State != ConnectionState.Closed;
        if (_stream == null)
        {
            CloseLater(_opening);
        }

        Forget(_opening);
        Forget(_reading);
        Forget(_writing);
        _stream?.Dispose();
        _stream = null;
        _opening = null;
        _reading = null;
        _writing = null;
        _toSend.Length = 0;
        _lines.Clear();
        State = ConnectionState.Closed;
        ModLog.Verbose($"TwitchConnection.Close: there was one={had}");
        return had;
    }

    /// Sends a line as soon as the connection is free. Returns the characters that wait.
    internal int Send(string line)
    {
        _toSend.Append(line).Append("\r\n");
        ModLog.Verbose($"TwitchConnection.Send: length={line.Length}, waiting={_toSend.Length}");
        return _toSend.Length;
    }

    /// Every frame on the game thread: takes what arrived. Returns the new lines, mostly none.
    internal IReadOnlyList<string> Tick()
    {
        _arrived.Clear();
        try
        {
            FinishOpening();
            if (State == ConnectionState.Open)
            {
                Write();
                Read();
            }
        }
        catch (AggregateException ex)
        {
            Fail(ex.GetBaseException());
            ModLog.Verbose($"TwitchConnection.Tick: a background step failed - {ex.GetType().FullName}: {ex.Message}");
        }
        catch (IOException ex) // the network went away between two frames
        {
            Fail(ex);
            ModLog.Verbose($"TwitchConnection.Tick: the network failed - {ex.GetType().FullName}: {ex.Message}");
        }
        catch (InvalidOperationException ex) // the stream was closed from the other side
        {
            Fail(ex);
            ModLog.Verbose($"TwitchConnection.Tick: the stream is closed - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchConnection.Tick", RuleLog.DetailSeconds, $"TwitchConnection.Tick: state={State}, " +
                $"lines={_arrived.Count}");
        }
        return _arrived;
    }

    // runs in the background: everything here may wait for the network
    private static Stream Connect(string host, int port)
    {
        var client = new TcpClient();
        client.Connect(host, port);
        var secure = new SslStream(client.GetStream(), false);
        secure.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);
        RuleLog.Verbose($"TwitchConnection.Connect: {host}:{port}, protocol={secure.SslProtocol}");
        return secure;
    }

    private void FinishOpening()
    {
        bool finished = State == ConnectionState.Opening && _opening.IsCompleted;
        if (finished)
        {
            _stream = _opening.Result; // throws what went wrong in the background
            State = ConnectionState.Open;
            _reading = _stream.ReadAsync(_buffer, 0, BufferBytes);
            ModLog.State("twitch connection", "opening", "open", $"{Host}:{Port}");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchConnection.FinishOpening", RuleLog.DetailSeconds,
                $"TwitchConnection.FinishOpening: finished={finished}, state={State}");
        }
    }

    private void Write()
    {
        bool free = _writing == null || _writing.IsCompleted;
        if (free && _writing != null)
        {
            _writing.Wait(); // finished already: this only throws what went wrong
        }

        if (free && _toSend.Length > 0)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(_toSend.ToString());
            _toSend.Length = 0;
            _writing = _stream.WriteAsync(bytes, 0, bytes.Length);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchConnection.Write", RuleLog.DetailSeconds,
                $"TwitchConnection.Write: free={free}, waiting={_toSend.Length} characters");
        }
    }

    private void Read()
    {
        int reads = 0;
        while (State == ConnectionState.Open && reads < MostReadsPerFrame && _reading.IsCompleted)
        {
            int count = _reading.Result;
            reads++;
            if (count == 0)
            {
                Fail(new IOException("Twitch closed the connection"));
            }
            else
            {
                _arrived.AddRange(_lines.Add(_buffer, count));
                _reading = _stream.ReadAsync(_buffer, 0, BufferBytes);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchConnection.Read", RuleLog.DetailSeconds, $"TwitchConnection.Read: reads={reads}, " +
                $"lines={_arrived.Count}");
        }
    }

    private void Fail(Exception reason)
    {
        ConnectionState before = State;
        Close();
        State = ConnectionState.Failed;
        Problem = $"{reason.GetType().Name}: {reason.Message}";
        ModLog.State("twitch connection", before.ToString(), "failed", Problem);
    }

    // the player changed the channel while the connection was still being made: close it as soon as it is there
    private static void CloseLater(Task<Stream> opening)
    {
        opening?.ContinueWith(t => t.Result.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion);
        ModLog.Verbose($"TwitchConnection.CloseLater: still opening={opening != null}");
    }

    // a task that is left behind fails when its stream closes: somebody has to look at that, or .NET reports it later
    private static void Forget(Task task)
    {
        task?.ContinueWith(t => t.Exception?.Handle(_ => t.IsFaulted), TaskContinuationOptions.OnlyOnFaulted);
        ModLog.Verbose($"TwitchConnection.Forget: status={(task == null ? "<none>" : task.Status.ToString())}");
    }
}
