// KickFeature.cs - reads the Kick chat of the channel the player typed and hands it to the chat box.

using System;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Configuration;
using KyStreamerChat.Core;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.Kick.Domain;
using KyStreamerChat.Integrations.Network;

namespace KyStreamerChat.Features.Kick.Infrastructure;

/// <summary>
///     Reads the Kick chat in three steps: asks for the number of the chat room, asks where the chat is right now, then
///     opens the line to it. When one step fails, it starts again after a while.
/// </summary>
internal sealed class KickFeature : PlatformFeature, IFeature
{
    // the service asks for a sign of life after two quiet minutes
    private const double LongestSilence = 200d;
    private readonly SocketLink _line = new("kick chat line");
    private readonly ConnectionWatch _watch = new(LongestSilence);
    private WebAsk<JsonValue> _ask;
    private string _channelId = "";
    private string _chatRoom = "";
    private string _problem = "";

    internal KickFeature(ChatLog log, IClock clock) : base(ChatPlatform.Kick, log, clock)
    {
        Instance = this;
        ModLog.Verbose($"KickFeature: made, id={Id}");
    }

    internal static KickFeature Instance { get; private set; }
    internal override ConnectionState State => _ask == null ? _line.State : ConnectionState.Opening;
    internal override string Problem => _problem;
    protected override ConfigEntry<bool> Switch => ModSettings.EnableKick;
    protected override ConfigEntry<string> ChannelSetting => ModSettings.KickChannel;

    /// What a message of the line does. Also the way in for the tests: the same path as a real one.
    internal ChatEventKind Handle(string message)
    {
        ChatEvent happened = Read(message);
        switch (happened.Kind)
        {
            case ChatEventKind.Joined:
                _watch.Worked();
                _problem = "";
                break;
            case ChatEventKind.Ping:
                _line.Send(KickEvents.Pong);
                break;
            case ChatEventKind.Reconnect:
                GiveUp(Clock.Now, "Kick refused the connection");
                break;
            default:
                Apply(happened);
                break;
        }

        if (RuleLog.IsOn() && ModLog.IsDue("KickFeature.Handle", RuleLog.StatusSeconds))
        {
            ModLog.Every("KickFeature.Handle", RuleLog.StatusSeconds, $"KickFeature.Handle: {happened.Kind}");
        }

        return happened.Kind;
    }

    /// <inheritdoc />
    protected override string NameOf(string typed)
    {
        string name = KickChannel.Name(typed);
        ModLog.Verbose($"KickFeature.NameOf: returns '{name}'");
        return name;
    }

    /// <inheritdoc />
    protected override void Work(double now)
    {
        if (_ask != null && _ask.Tick())
        {
            WebAsk<JsonValue> answered = _ask;
            _ask = null;
            Use(answered, now);
        }

        Listen(now);
        if (_ask == null && _line.State == ConnectionState.Closed && _watch.MayOpen(now))
        {
            AskNext();
        }

        if (RuleLog.IsOn() && ModLog.IsDue("KickFeature.Work", RuleLog.DetailSeconds))
        {
            ModLog.Every("KickFeature.Work", RuleLog.DetailSeconds, $"KickFeature.Work: state={State}, {_chatRoom}");
        }
    }

    private void Listen(double now)
    {
        foreach (string message in _line.Tick())
        {
            _watch.Heard(now);
            Handle(message);
        }

        bool open = _line.State == ConnectionState.Opening || _line.State == ConnectionState.Open;
        if (_line.State == ConnectionState.Failed || (open && _watch.IsSilent(now)))
        {
            GiveUp(now, _line.Problem.Length > 0 ? _line.Problem : "nothing was heard for too long");
        }

        if (RuleLog.IsOn() && ModLog.IsDue("KickFeature.Listen", RuleLog.DetailSeconds))
        {
            ModLog.Every("KickFeature.Listen", RuleLog.DetailSeconds, $"KickFeature.Listen: {_line.State}");
        }
    }

    /// <inheritdoc />
    protected override void Disconnect()
    {
        _ask?.Stop();
        _ask = null;
        bool had = _line.Close();
        _chatRoom = "";
        _problem = "";
        _watch.StartOver(Clock.Now);
        ModLog.Verbose($"KickFeature.Disconnect: there was a line={had}");
    }

    private static ChatEvent Read(string message)
    {
        ChatEvent happened;
        try
        {
            happened = KickEvents.From(JsonReader.Read(message));
        }
        catch (FormatException ex)
        {
            ModLog.Verbose($"KickFeature.Read: not readable - {ex.GetType().FullName}: {ex.Message}");
            happened = new ChatEvent { Subject = "not readable" };
        }

        if (RuleLog.IsOn() && ModLog.IsDue("KickFeature.Read", RuleLog.StatusSeconds))
        {
            ModLog.Every("KickFeature.Read", RuleLog.StatusSeconds, $"KickFeature.Read: returns {happened.Kind}");
        }

        return happened;
    }

    private void AskNext()
    {
        _ask = _chatRoom.Length == 0
            ? new WebAsk<JsonValue>(new WebQuestion(KickChannel.InfoAddress(Channel)), JsonReader.Read)
            : new WebAsk<JsonValue>(
                new WebQuestion(KickChannel.ConnectionAddress)
                {
                    Body = KickChannel.ConnectionQuestion(Guid.NewGuid())
                }, JsonReader.Read);
        ModLog.Verbose($"KickFeature.AskNext: channel={Channel}, chat room='{_chatRoom}'");
    }

    private void Use(WebAsk<JsonValue> answered, double now)
    {
        bool wasRoom = _chatRoom.Length == 0;
        string line = answered.Answer == null || wasRoom ? "" : KickChannel.LineAddress(answered.Answer);
        if (answered.Answer != null && wasRoom)
        {
            _chatRoom = answered.Answer["chatroom"]["id"].Text;
            _channelId = answered.Answer["id"].Text;
            Joined(answered.Answer["user_id"].Text);
        }

        if (line.Length > 0)
        {
            _watch.Opening(now);
            _line.Open(line);
            foreach (string topic in KickChannel.Topics(_chatRoom, _channelId))
            {
                _line.Send(KickChannel.Subscribe(topic));
            }
        }
        else if (!wasRoom || _chatRoom.Length == 0)
        {
            GiveUp(now, answered.Status == WebAsk<JsonValue>.NotFound ? StatusText.NoSuchChannel : answered.Problem);
        }
        else
        {
            // the chat room is known now: the next step asks where the chat is
        }

        ModLog.Verbose($"KickFeature.Use: chat room={_chatRoom}, line={line.Length > 0}, problem='{answered.Problem}'");
    }

    private void GiveUp(double now, string problem)
    {
        _line.Close();
        _problem = problem;
        double wait = _watch.Lost(now);
        ModLog.State("kick chat", "connecting", "waiting", $"{problem}, next try in {wait:0} s");
    }
}
