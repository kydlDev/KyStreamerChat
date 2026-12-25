// TwitchFeature.cs - reads the Twitch chat of the channel the player typed and hands it to the chat box.

using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Configuration;
using KyStreamerChat.Core;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.Twitch.Domain;
using KyStreamerChat.Integrations.Network;

namespace KyStreamerChat.Features.Twitch.Infrastructure;

/// <summary>
///     Reads the Twitch chat: connects as a guest, joins the channel, and connects again when the connection is lost.
/// </summary>
internal sealed class TwitchFeature : PlatformFeature, IFeature
{
    // Twitch asks for a sign of life about every five minutes: longer silence means a dead connection
    private const double LongestSilence = 400d;
    private const int GuestNumber = 48213;
    private readonly TwitchConnection _connection = new();
    private readonly ConnectionWatch _watch = new(LongestSilence);

    internal TwitchFeature(ChatLog log, IClock clock) : base(ChatPlatform.Twitch, log, clock)
    {
        Instance = this;
        ModLog.Verbose($"TwitchFeature: made, id={Id}");
    }

    internal static TwitchFeature Instance { get; private set; }
    internal override ConnectionState State => _connection.State;
    internal override string Problem => _connection.Problem;
    protected override ConfigEntry<bool> Switch => ModSettings.EnableTwitch;
    protected override ConfigEntry<string> ChannelSetting => ModSettings.TwitchChannel;

    /// What a line of the connection does. Also the way in for the tests: the same path as a real line.
    internal ChatEventKind Handle(string line)
    {
        ChatEvent happened = TwitchEvents.From(IrcParser.Parse(line));
        switch (happened.Kind)
        {
            case ChatEventKind.Joined:
                _watch.Worked();
                Joined(happened.Subject);
                break;
            case ChatEventKind.Ping:
                _connection.Send("PONG :" + happened.Subject);
                break;
            case ChatEventKind.Reconnect:
                Connect(Clock.Now);
                break;
            default:
                Apply(happened);
                break;
        }

        if (RuleLog.IsOn() && ModLog.IsDue("TwitchFeature.Handle", RuleLog.StatusSeconds))
        {
            ModLog.Every("TwitchFeature.Handle", RuleLog.StatusSeconds, $"TwitchFeature.Handle: {happened.Kind}");
        }

        return happened.Kind;
    }

    /// <inheritdoc />
    protected override string NameOf(string typed)
    {
        string name = TwitchChannel.Name(typed);
        ModLog.Verbose($"TwitchFeature.NameOf: returns '{name}'");
        return name;
    }

    /// <inheritdoc />
    protected override void Work(double now)
    {
        foreach (string line in _connection.Tick())
        {
            _watch.Heard(now);
            Handle(line);
        }

        bool open = _connection.State != ConnectionState.Closed;
        if (_connection.State == ConnectionState.Failed || (open && _watch.IsSilent(now)))
        {
            _connection.Close();
            _watch.Lost(now);
        }

        if (_connection.State == ConnectionState.Closed && _watch.MayOpen(now))
        {
            Connect(now);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("TwitchFeature.Work", RuleLog.DetailSeconds))
        {
            ModLog.Every("TwitchFeature.Work", RuleLog.DetailSeconds, $"TwitchFeature.Work: state={State}");
        }
    }

    /// <inheritdoc />
    protected override void Disconnect()
    {
        bool had = _connection.Close();
        _watch.StartOver(Clock.Now);
        ModLog.Verbose($"TwitchFeature.Disconnect: there was a connection={had}");
    }

    private void Connect(double now)
    {
        _watch.Opening(now);
        _connection.Open();
        _connection.Send("CAP REQ :twitch.tv/tags twitch.tv/commands");
        _connection.Send($"NICK justinfan{GuestNumber}"); // the name Twitch gives to readers without an account
        _connection.Send("JOIN #" + Channel);
        ModLog.Verbose($"TwitchFeature.Connect: channel={Channel}");
    }
}
