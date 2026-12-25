// PlatformFeature.cs - what the chat of every platform has in common.

using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Configuration;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Integrations.Network;
using KyStreamerChat.Integrations.Unity;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     What the chat of every platform has in common: the channel name the player typed, starting over when it changes,
///     and handing messages and moderator actions to the chat box. No name = no connection.
/// </summary>
internal abstract class PlatformFeature : IFeature
{
    private readonly ChatLog _log;
    private FrameRunner _runner;
    private string _typed = "";

    protected PlatformFeature(ChatPlatform platform, ChatLog log, IClock clock)
    {
        Platform = platform;
        Clock = clock;
        _log = log;
        ModLog.Verbose($"PlatformFeature: made, platform={platform}");
    }

    internal ChatPlatform Platform { get; }

    /// The channel the player chose; empty for none.
    internal string Channel { get; private set; } = "";

    /// The id the emote services know the channel by; empty until the platform told it.
    internal string RoomId { get; private set; } = "";

    /// Closed, Opening, Open or Failed.
    internal abstract ConnectionState State { get; }

    /// For the F6 page, the tests and the log: "Open #name room=12", "Failed #name ...".
    internal string Status =>
        $"{State} #{Channel} room={(RoomId.Length > 0 ? RoomId : "<none>")} {Problem}".Trim();

    /// What the player reads on the Status page of the F6 menu.
    internal string ForPlayer => Loc.T(StatusText.Key(IsEnabled(), ChannelSetting.Value, Channel,
            State == ConnectionState.Open, Problem))
        .Replace("{0}", Channel).Replace("{1}", Problem);

    /// Why there is no chat; empty while it works.
    internal abstract string Problem { get; }

    protected IClock Clock { get; }

    /// The name viewers tag to reach the streamer.
    protected virtual string TagName => Channel;

    protected abstract ConfigEntry<bool> Switch { get; }
    protected abstract ConfigEntry<string> ChannelSetting { get; }
    public string Id => Platform.ToString().ToLowerInvariant();

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(Switch);
        if (RuleLog.IsOn() && ModLog.IsDue($"PlatformFeature.IsEnabled {Platform}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"PlatformFeature.IsEnabled {Platform}", RuleLog.DetailSeconds,
                $"PlatformFeature.IsEnabled: {Platform}, returns {enabled}");
        }

        return enabled;
    }

    public bool Start()
    {
        _runner = FrameRunner.Create($"KyStreamerChat {Platform}", Tick);
        ModLog.State($"{Platform} chat", "stopped", "started", $"channel '{ChannelSetting.Value}'");
        return _runner != null;
    }

    public bool Stop()
    {
        bool stopped = _runner == null || _runner.Stop();
        _runner = null;
        Leave();
        ModLog.State($"{Platform} chat", "started", "stopped", $"runner stopped {stopped}");
        return stopped;
    }

    /// The channel's name in what the player typed; empty when it cannot be one.
    protected abstract string NameOf(string typed);

    /// Every frame while a channel is chosen.
    protected abstract void Work(double now);

    /// The channel is left: nothing of its connection stays.
    protected abstract void Disconnect();

    /// The platform told the id of the channel. Returns whether it is a new one.
    protected bool Joined(string roomId)
    {
        bool isNew = roomId.Length > 0 && RoomId != roomId; // the same id: only the connection is a new one
        if (isNew)
        {
            RoomId = roomId;
            ModLog.Info($"{Platform} chat: joined - channel={Channel}, room={RoomId}");
        }

        ModLog.Verbose($"PlatformFeature.Joined: {Platform}, room={roomId}, new={isNew}");
        return isNew;
    }

    /// What every platform does with a message or a moderator's action. Returns how many messages are kept.
    protected int Apply(ChatEvent happened)
    {
        switch (happened.Kind)
        {
            case ChatEventKind.Message:
                Take(happened.Message);
                break;
            case ChatEventKind.MessageDeleted:
                _log.RemoveMessage(Platform, happened.Subject);
                break;
            case ChatEventKind.UserCleared:
                _log.RemoveUser(Platform, happened.Subject);
                break;
            case ChatEventKind.ChatCleared:
                _log.RemovePlatform(Platform);
                break;
            default:
                if (RuleLog.IsOn() && ModLog.IsDue("PlatformFeature.Apply.Other", RuleLog.DetailSeconds))
                {
                    ModLog.Every("PlatformFeature.Apply.Other", RuleLog.DetailSeconds,
                        $"PlatformFeature.Apply: {Platform}, nothing to do for {happened.Kind} {happened.Subject}");
                }

                break;
        }

        if (RuleLog.IsOn() && ModLog.IsDue("PlatformFeature.Apply", RuleLog.StatusSeconds))
        {
            ModLog.Every("PlatformFeature.Apply", RuleLog.StatusSeconds,
                $"PlatformFeature.Apply: {Platform}, {happened.Kind}, kept={_log.Messages.Count}");
        }

        return _log.Messages.Count;
    }

    private void Take(ChatMessage message)
    {
        bool support = message.Support != SupportKind.None;
        AlertSettings alert = message.Support == SupportKind.Raid ? ModSettings.Raids : ModSettings.Donations;
        bool shown = alert.Show.Value;
        bool wanted = !support || (shown && !_log.Has(Platform, message.Id));
        if (support && !shown && message.Text.Length > 0)
        {
            message.Support = SupportKind.None; // what the viewer wrote is still a message
            wanted = true;
        }

        wanted &= !HiddenNames.Hides(message, ModSettings.HideBots.Value, ModSettings.HiddenNames.Value);
        if (wanted)
        {
            message.At = Clock.Now;
            message.IsForStreamer = Mentions.IsForStreamer(message, TagName);
            _log.Add(message);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("PlatformFeature.Take", RuleLog.StatusSeconds))
        {
            ModLog.Every("PlatformFeature.Take", RuleLog.StatusSeconds,
                $"PlatformFeature.Take: {Platform}, support={message.Support}, wanted={wanted}");
        }
    }

    private void Tick()
    {
        if (_typed != ChannelSetting.Value)
        {
            Leave();
            _typed = ChannelSetting.Value;
            Channel = NameOf(_typed);
        }

        if (Channel.Length > 0)
        {
            Work(Clock.Now);
        }

        if (RuleLog.IsOn() && ModLog.IsDue($"PlatformFeature.Tick {Platform}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"PlatformFeature.Tick {Platform}", RuleLog.DetailSeconds,
                $"PlatformFeature.Tick: {Platform}, {Status}");
        }
    }

    private void Leave()
    {
        Disconnect();
        RoomId = "";
        Channel = "";
        _typed = "";
        int removed = _log.RemovePlatform(Platform);
        ModLog.Verbose($"PlatformFeature.Leave: {Platform}, messages removed={removed}");
    }
}
