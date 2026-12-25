// SocketLink.cs - an open line (WebSocket) to a service that sends messages by itself.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using KydlCore.Common;
using KyStreamerChat.Core;

namespace KyStreamerChat.Integrations.Network;

/// <summary>
///     An open line (WebSocket) to a service that sends messages by itself. The waiting is done by tasks in the
///     background; Tick only looks whether one has finished, so the game never waits for the network.
/// </summary>
internal sealed class SocketLink
{
    private const int BufferBytes = 16384;
    private const int MostBytes = 4194304;
    private const int MostReadsPerFrame = 8;
    private readonly List<string> _arrived = new();
    private readonly ArraySegment<byte> _buffer = new(new byte[BufferBytes]);
    private readonly MemoryStream _message = new();
    private readonly string _name;
    private readonly Queue<string> _toSend = new();
    private BackgroundWork<bool> _opening;
    private BackgroundWork<WebSocketReceiveResult> _reading;
    private ClientWebSocket _socket;
    private BackgroundWork<bool> _writing;

    internal SocketLink(string name)
    {
        _name = name;
        ModLog.Verbose($"SocketLink: {name}");
    }

    internal ConnectionState State { get; private set; }

    /// Why the line failed; empty while it works.
    internal string Problem { get; private set; } = "";

    /// Starts to connect. Returns whether the background work is running.
    internal bool Open(string address)
    {
        Close();
        State = ConnectionState.Opening;
        Problem = "";
        var socket = new ClientWebSocket();
        _socket = socket;
        var place = new Uri(address);
        _opening = BackgroundTasks.Follow(Task.Run(() => socket.ConnectAsync(place, CancellationToken.None)));
        ModLog.State(_name, "closed", "opening", place.Host);
        return State == ConnectionState.Opening;
    }

    /// Ends the line. Returns whether there was one.
    internal bool Close()
    {
        bool had = State != ConnectionState.Closed;
        _socket?.Abort();
        _socket?.Dispose();
        _socket = null;
        _opening = null;
        _reading = null;
        _writing = null;
        _toSend.Clear();
        _message.SetLength(0);
        State = ConnectionState.Closed;
        ModLog.Verbose($"SocketLink.Close: {_name}, there was one={had}");
        return had;
    }

    /// Sends a message as soon as the line is free. Returns how many wait.
    internal int Send(string entry)
    {
        _toSend.Enqueue(entry);
        ModLog.Verbose($"SocketLink.Send: {_name}, length={entry.Length}, waiting={_toSend.Count}");
        return _toSend.Count;
    }

    /// Every frame on the game thread. Returns the messages that arrived, mostly none.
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
        catch (WebSocketException ex) // the line went away between two frames
        {
            Fail(ex);
            ModLog.Verbose($"SocketLink.Tick: the line failed - {ex.GetType().FullName}: {ex.Message}");
        }
        catch (InvalidOperationException ex) // it was closed from the other side
        {
            Fail(ex);
            ModLog.Verbose($"SocketLink.Tick: the line is closed - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.IsOn() && ModLog.IsDue($"SocketLink.Tick {_name}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"SocketLink.Tick {_name}", RuleLog.DetailSeconds,
                $"SocketLink.Tick: {_name}, state={State}, messages={_arrived.Count}");
        }

        return _arrived;
    }

    private void FinishOpening()
    {
        bool finished = State == ConnectionState.Opening && _opening.IsOver;
        if (finished && _opening.Problem != null)
        {
            Fail(_opening.Problem);
        }
        else if (finished)
        {
            State = ConnectionState.Open;
            _reading = Receive();
            ModLog.State(_name, "opening", "open", $"waiting to be sent {_toSend.Count}");
        }
        else
        {
            // it is open already, or still on its way
        }

        if (RuleLog.IsOn() && ModLog.IsDue("SocketLink.FinishOpening", RuleLog.DetailSeconds))
        {
            ModLog.Every("SocketLink.FinishOpening", RuleLog.DetailSeconds,
                $"SocketLink.FinishOpening: {_name}, finished={finished}, state={State}");
        }
    }

    private void Write()
    {
        bool free = _writing == null || _writing.IsOver;
        if (free && _writing?.Problem != null)
        {
            Fail(_writing.Problem);
        }
        else if (free && _toSend.Count > 0)
        {
            var bytes = new ArraySegment<byte>(Encoding.UTF8.GetBytes(_toSend.Dequeue()));
            _writing = BackgroundTasks.Follow(_socket.SendAsync(bytes, WebSocketMessageType.Text, true,
                CancellationToken.None));
        }
        else
        {
            // the message before is still on its way, or there is none
        }

        if (RuleLog.IsOn() && ModLog.IsDue("SocketLink.Write", RuleLog.DetailSeconds))
        {
            ModLog.Every("SocketLink.Write", RuleLog.DetailSeconds,
                $"SocketLink.Write: {_name}, free={free}, waiting={_toSend.Count}");
        }
    }

    private void Read()
    {
        int reads = 0;
        while (State == ConnectionState.Open && reads < MostReadsPerFrame && _reading.IsOver)
        {
            reads++;
            if (_reading.Problem != null)
            {
                Fail(_reading.Problem);
            }
            else
            {
                Take(_reading.Answer);
            }
        }

        if (RuleLog.IsOn() && ModLog.IsDue("SocketLink.Read", RuleLog.DetailSeconds))
        {
            ModLog.Every("SocketLink.Read", RuleLog.DetailSeconds, $"SocketLink.Read: {_name}, reads={reads}");
        }
    }

    private void Take(WebSocketReceiveResult part)
    {
        _message.Write(_buffer.Array, 0, part.Count);
        if (part.MessageType == WebSocketMessageType.Close || _message.Length > MostBytes)
        {
            Fail(new IOException($"the service ended it: {part.CloseStatusDescription}"));
        }
        else
        {
            Finish(part.EndOfMessage);
            _reading = Receive();
        }

        if (RuleLog.IsOn() && ModLog.IsDue("SocketLink.Take", RuleLog.DetailSeconds))
        {
            ModLog.Every("SocketLink.Take", RuleLog.DetailSeconds, $"SocketLink.Take: {_name}, {part.Count} bytes");
        }
    }

    private BackgroundWork<WebSocketReceiveResult> Receive()
    {
        var work = new BackgroundWork<WebSocketReceiveResult>(
            _socket.ReceiveAsync(_buffer, CancellationToken.None));
        if (RuleLog.IsOn() && ModLog.IsDue("SocketLink.Receive", RuleLog.DetailSeconds))
        {
            ModLog.Every("SocketLink.Receive", RuleLog.DetailSeconds,
                $"SocketLink.Receive: {_name}, there at once={work.IsOver}");
        }

        return work;
    }

    private void Finish(bool complete)
    {
        if (complete)
        {
            _arrived.Add(Encoding.UTF8.GetString(_message.ToArray()));
            _message.SetLength(0);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("SocketLink.Finish", RuleLog.DetailSeconds))
        {
            ModLog.Every("SocketLink.Finish", RuleLog.DetailSeconds, $"SocketLink.Finish: complete={complete}");
        }
    }

    private void Fail(Exception reason)
    {
        ConnectionState before = State;
        Close();
        State = ConnectionState.Failed;
        Problem = $"{reason.GetType().Name}: {reason.Message}";
        ModLog.State(_name, before.ToString(), "failed", Problem);
    }
}
