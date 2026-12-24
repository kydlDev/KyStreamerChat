// TwitchFeature.cs - reads the Twitch chat of the channel the player typed and hands it to the chat box.

using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Configuration;
using KyStreamerChat.Core;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Twitch.Domain;
using KyStreamerChat.Integrations.Unity;

namespace KyStreamerChat.Features.Twitch.Infrastructure;

/// <summary>
///     Reads the Twitch chat of the channel the player typed: connects as a guest, joins the channel, and connects
///     again when the connection is lost or the player types another name. No name = no connection.
/// </summary>
internal sealed class TwitchFeature : IFeature
{
    internal const string FeatureId = "twitch";

    // Twitch asks for a sign of life about every five minutes: longer silence means a dead connection
    private const double LongestSilence = 400d;
    private const double LongestOpening = 30d;
    private const int GuestNumber = 48213;
    private readonly IClock _clock;
    private readonly TwitchConnection _connection = new();
    private readonly ChatLog _log;
    private readonly RetryDelay _retry = new();
    private string _channel = "";
    private double _heardAt;
    private double _retryAt;
    private FrameRunner _runner;
    private string _typed = "";

    internal TwitchFeature(ChatLog log, IClock clock)
    {
        _clock = clock;
        _log = log;
        Instance = this;
        ModLog.Verbose($"TwitchFeature: made, id={FeatureId}");
    }

    internal static TwitchFeature Instance { get; private set; }

    /// The id of the joined channel; empty until Twitch told it.
    internal string RoomId { get; private set; } = "";

    /// For the tests and the log: "Open #name", "Failed ...".
    internal string Status =>
        $"{_connection.State} #{_channel} room={(RoomId.Length > 0 ? RoomId : "<none>")} {_connection.Problem}".Trim();

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(ModSettings.EnableTwitch);
        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchFeature.IsEnabled", RuleLog.DetailSeconds, $"TwitchFeature.IsEnabled: returns " +
                $"{enabled}");
        }
        return enabled;
    }

    public bool Start()
    {
        _runner = FrameRunner.Create("KyStreamerChat Twitch", Tick);
        ModLog.State("twitch chat", "stopped", "started", $"channel '{ModSettings.TwitchChannel.Value}'");
        return _runner != null;
    }

    public bool Stop()
    {
        bool stopped = _runner == null || _runner.Stop();
        _runner = null;
        Leave();
        ModLog.State("twitch chat", "started", "stopped", $"runner stopped {stopped}");
        return stopped;
    }

    /// What a line of the connection does. Also the way in for the tests: the same path as a real line.
    internal TwitchEventKind Handle(string line)
    {
        TwitchEvent happened = TwitchEvents.From(IrcParser.Parse(line));
        switch (happened.Kind)
        {
            case TwitchEventKind.Message:
                happened.Message.At = _clock.Now;
                _log.Add(happened.Message);
                break;
            case TwitchEventKind.MessageDeleted:
                _log.RemoveMessage(ChatPlatform.Twitch, happened.Subject);
                break;
            case TwitchEventKind.UserCleared:
                _log.RemoveUser(ChatPlatform.Twitch, happened.Subject);
                break;
            case TwitchEventKind.ChatCleared:
                _log.RemovePlatform(ChatPlatform.Twitch);
                break;
            case TwitchEventKind.Joined:
                Joined(happened.Subject);
                break;
            case TwitchEventKind.Ping:
                _connection.Send("PONG :" + happened.Subject);
                break;
            case TwitchEventKind.Reconnect:
                Connect();
                break;
            default:
                if (RuleLog.IsOn())
                {
                    ModLog.Every("TwitchFeature.Handle.Other", RuleLog.DetailSeconds,
                        $"TwitchFeature.Handle: nothing to do for {happened.Subject}");
                }
                break;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchFeature.Handle", RuleLog.StatusSeconds, $"TwitchFeature.Handle: returns " +
                $"{happened.Kind}");
        }
        return happened.Kind;
    }

    private void Tick()
    {
        double now = _clock.Now;
        if (_typed != ModSettings.TwitchChannel.Value)
        {
            Leave();
            _typed = ModSettings.TwitchChannel.Value;
            _channel = TwitchChannel.Name(_typed);
            _retryAt = now;
        }

        foreach (string line in _connection.Tick())
        {
            _heardAt = now;
            Handle(line);
        }

        KeepConnected(now);
        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchFeature.Tick", RuleLog.DetailSeconds, $"TwitchFeature.Tick: {Status}");
        }
    }

    private void KeepConnected(double now)
    {
        double patience = _connection.State == ConnectionState.Opening ? LongestOpening : LongestSilence;
        bool silent = _connection.State != ConnectionState.Closed && now - _heardAt > patience;
        if (_connection.State == ConnectionState.Failed || silent)
        {
            _connection.Close();
            _retryAt = now + _retry.Next();
        }

        if (_channel.Length > 0 && _connection.State == ConnectionState.Closed && now >= _retryAt)
        {
            Connect();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("TwitchFeature.KeepConnected", RuleLog.DetailSeconds,
                $"TwitchFeature.KeepConnected: state={_connection.State}, silent={silent}, next try in " +
                $"{_retryAt - now:0} s");
        }
    }

    private void Connect()
    {
        _heardAt = _clock.Now;
        _connection.Open();
        _connection.Send("CAP REQ :twitch.tv/tags twitch.tv/commands");
        _connection.Send($"NICK justinfan{GuestNumber}"); // the name Twitch gives to readers without an account
        _connection.Send("JOIN #" + _channel);
        ModLog.Verbose($"TwitchFeature.Connect: channel={_channel}");
    }

    private void Joined(string roomId)
    {
        bool isNew = roomId.Length > 0 && RoomId != roomId; // the same id: only the connection is a new one
        _retry.Reset();
        if (isNew)
        {
            RoomId = roomId;
            ModLog.Info($"Twitch chat: joined - channel={_channel}, room={RoomId}");
        }

        ModLog.Verbose($"TwitchFeature.Joined: room={roomId}, new={isNew}");
    }

    private void Leave()
    {
        _connection.Close();
        _retry.Reset();
        RoomId = "";
        _channel = "";
        _typed = "";
        int removed = _log.RemovePlatform(ChatPlatform.Twitch);
        ModLog.Verbose($"TwitchFeature.Leave: messages removed={removed}");
    }
}
