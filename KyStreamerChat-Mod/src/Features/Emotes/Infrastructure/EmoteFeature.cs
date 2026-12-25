// EmoteFeature.cs - keeps the emotes of BTTV, 7TV and FFZ for everybody and for the joined channels.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Configuration;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Integrations.Network;
using KyStreamerChat.Integrations.Unity;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     Keeps the emotes of BTTV, 7TV and FFZ: the ones for everybody and the ones of the joined channels. An emote the
///     streamer adds appears during the game: 7TV tells it at once, the channel's lists of BTTV and FFZ are read every
///     minute, and all lists every few minutes.
/// </summary>
internal sealed class EmoteFeature : IFeature
{
    internal const string FeatureId = "emotes";
    private const double SecondsBetweenReloads = 300d;
    private const double SecondsBetweenLooks = 60d;

    // 7TV sends a sign of life every 45 seconds, BTTV none at all
    private const double SevenTvSilence = 150d;
    private const double BttvSilence = 86400d;

    private readonly EmoteNews _bttv = new("bttv news", EmoteChanges.BttvAddress, BttvSilence);
    private readonly IClock _clock;
    private readonly List<EmoteLoad> _loads = new();
    private readonly Dictionary<ChatPlatform, string> _rooms = new();
    private readonly Dictionary<string, ChatPlatform> _sets = new();
    private readonly EmoteNews _sevenTv = new("7tv news", EmoteChanges.SevenTvAddress, SevenTvSilence);
    private bool _asksChanged = true;
    private double _lookAt;
    private double _reloadAt;
    private FrameRunner _runner;

    internal EmoteFeature(EmoteBook book, IClock clock, IReadOnlyList<PlatformFeature> platforms)
    {
        Book = book;
        Pictures = new EmotePictures(book);
        _clock = clock;
        Platforms = platforms;
        Instance = this;
        ModLog.Verbose($"EmoteFeature: made, platforms={platforms.Count}");
    }

    internal static EmoteFeature Instance { get; private set; }

    internal EmoteBook Book { get; }

    /// The chats whose emotes it keeps.
    internal IReadOnlyList<PlatformFeature> Platforms { get; }

    /// 7TV tells about a new emote at once; without its line the lists are read again every few minutes.
    internal bool HearsSevenTv => _sevenTv.State == ConnectionState.Open;

    internal bool HearsBttv => _bttv.State == ConnectionState.Open;

    internal EmotePictures Pictures { get; }

    /// For the F6 page and the tests.
    internal string Status => $"{Book.Count} emotes, 7TV news {_sevenTv.State}, BTTV news {_bttv.State}";

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(ModSettings.EnableEmotes);
        if (RuleLog.IsOn() && ModLog.IsDue("EmoteFeature.IsEnabled", RuleLog.DetailSeconds))
        {
            ModLog.Every("EmoteFeature.IsEnabled", RuleLog.DetailSeconds, $"EmoteFeature.IsEnabled: returns {enabled}");
        }

        return enabled;
    }

    public bool Start()
    {
        Reload();
        _runner = FrameRunner.Create("KyStreamerChat Emotes", Tick);
        ModLog.State("emotes", "stopped", "started", $"lists asked for {_loads.Count}");
        return _runner != null;
    }

    public bool Stop()
    {
        bool stopped = _runner == null || _runner.Stop();
        _runner = null;
        Drop(_ => true);
        _rooms.Clear();
        _sets.Clear();
        _asksChanged = true;
        Listen(_clock.Now);
        _sevenTv.Tick(_clock.Now);
        _bttv.Tick(_clock.Now);
        Book.Clear();
        Pictures.Clear();
        ModLog.State("emotes", "started", "stopped", $"runner stopped {stopped}");
        return stopped;
    }

    /// Loads every list again. Returns how many are on their way.
    internal int Reload()
    {
        Drop(_ => true);
        Load(ChatPlatform.Game, "");
        foreach (KeyValuePair<ChatPlatform, string> room in _rooms.Where(r => r.Value.Length > 0))
        {
            Load(room.Key, room.Value);
        }

        _reloadAt = _clock.Now + SecondsBetweenReloads;
        _lookAt = _clock.Now + SecondsBetweenLooks;
        ModLog.Verbose($"EmoteFeature.Reload: loading={_loads.Count}");
        return _loads.Count;
    }

    /// What a live message of 7TV or BTTV changes. Also the way in for the tests. Returns how many emotes changed.
    internal int Hear(EmoteService service, string message)
    {
        List<EmoteChange> changes = new();
        try
        {
            JsonValue json = JsonReader.Read(message);
            changes = service == EmoteService.SevenTv ? EmoteChanges.SevenTv(json) : EmoteChanges.Bttv(json);
        }
        catch (FormatException ex)
        {
            ModLog.Verbose($"EmoteFeature.Hear: not readable - {ex.GetType().FullName}: {ex.Message}");
        }

        foreach (EmoteChange change in changes)
        {
            ChatPlatform owner = _sets.TryGetValue(change.Source, out ChatPlatform known) ? known : ChatPlatform.Twitch;
            Book.Apply(change, owner);
            ModLog.Info($"Emotes: {service} changed {change.Added?.Name ?? change.NewName} ({change.Id})");
        }

        ModLog.Verbose($"EmoteFeature.Hear: {service}, length={message.Length}, changes={changes.Count}");
        return changes.Count;
    }

    private void Tick()
    {
        double now = _clock.Now;
        foreach (PlatformFeature platform in Platforms)
        {
            Follow(platform.Platform, platform.RoomId);
        }

        if (now >= _reloadAt)
        {
            Reload();
        }
        else if (now >= _lookAt)
        {
            Look(now);
        }
        else
        {
            // it is not time for either yet
        }

        Collect(now);
        Listen(now);
        foreach (string message in _sevenTv.Tick(now))
        {
            Hear(EmoteService.SevenTv, message);
        }

        foreach (string message in _bttv.Tick(now))
        {
            Hear(EmoteService.Bttv, message);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("EmoteFeature.Tick", RuleLog.DetailSeconds))
        {
            ModLog.Every("EmoteFeature.Tick", RuleLog.DetailSeconds,
                $"EmoteFeature.Tick: loading={_loads.Count}, {Status}");
        }
    }

    // the services that cannot tell about a new emote are asked more often; a list that is still on its way is enough
    private void Look(double now)
    {
        _lookAt = now + SecondsBetweenLooks;
        foreach (KeyValuePair<ChatPlatform, string> room in _rooms.Where(r => r.Value.Length > 0))
        {
            _loads.AddRange(EmoteAddresses.WithoutNews(room.Key)
                .Where(s => !_loads.Exists(l => l.Service == s && l.Owner == room.Key))
                .Select(s => new EmoteLoad(s, room.Key, room.Value)).ToList());
        }

        ModLog.Verbose($"EmoteFeature.Look: loading={_loads.Count}");
    }

    // another channel on this platform: its emotes instead of the old ones
    private void Follow(ChatPlatform platform, string room)
    {
        string before = _rooms.TryGetValue(platform, out string known) ? known : "";
        if (before != room)
        {
            _rooms[platform] = room;
            Drop(l => l.Owner == platform);
            _sets.Where(s => s.Value == platform).Select(s => s.Key).ToList().ForEach(s => _sets.Remove(s));
            _asksChanged = true;
            Book.Forget(platform);
            Load(platform, room);
        }

        if (RuleLog.IsOn() && ModLog.IsDue($"EmoteFeature.Follow {platform}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"EmoteFeature.Follow {platform}", RuleLog.DetailSeconds,
                $"EmoteFeature.Follow: {platform}, room '{room}', changed={before != room}");
        }
    }

    private void Load(ChatPlatform owner, string room)
    {
        if (owner == ChatPlatform.Game || room.Length > 0)
        {
            _loads.AddRange(EmoteAddresses.ServicesFor(owner).Select(s => new EmoteLoad(s, owner, room)));
        }

        ModLog.Verbose($"EmoteFeature.Load: {owner}, room='{room}', loading={_loads.Count}");
    }

    private void Drop(Predicate<EmoteLoad> which)
    {
        _loads.FindAll(which).ForEach(l => l.Stop());
        int dropped = _loads.RemoveAll(which);
        ModLog.Verbose($"EmoteFeature.Drop: {dropped}, left={_loads.Count}");
    }

    private void Collect(double now)
    {
        for (int i = _loads.Count - 1; i >= 0; i--)
        {
            EmoteLoad load = _loads[i];
            if (load.Tick(now))
            {
                int version = Book.Version;
                int kept = Book.Set(load.Service, load.Owner, load.List.Emotes);
                _loads.RemoveAt(i);
                if (load.Owner != ChatPlatform.Game && load.List.SetId.Length > 0)
                {
                    _asksChanged |= !_sets.ContainsKey(load.List.SetId);
                    _sets[load.List.SetId] = load.Owner;
                }

                if (Book.Version != version)
                {
                    ModLog.Info($"Emotes: {load.Service} {load.Owner} - {kept}");
                }
            }
        }

        if (RuleLog.IsOn() && ModLog.IsDue("EmoteFeature.Collect", RuleLog.DetailSeconds))
        {
            ModLog.Every("EmoteFeature.Collect", RuleLog.DetailSeconds, $"EmoteFeature.Collect: left={_loads.Count}");
        }
    }

    private void Listen(double now)
    {
        bool changed = false;
        if (_asksChanged) // not every frame: writing the questions leaves memory behind
        {
            _asksChanged = false;
            string twitch = _rooms.TryGetValue(ChatPlatform.Twitch, out string room) ? room : "";
            changed = _sevenTv.Want(_sets.Keys.OrderBy(s => s).Select(EmoteChanges.SevenTvAsk).ToArray(), now);
            changed |= _bttv.Want(twitch.Length > 0 ? new[] { EmoteChanges.BttvAsk(twitch) } : Array.Empty<string>(),
                now);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("EmoteFeature.Listen", RuleLog.DetailSeconds))
        {
            ModLog.Every("EmoteFeature.Listen", RuleLog.DetailSeconds,
                $"EmoteFeature.Listen: 7TV sets={_sets.Count}, changed={changed}");
        }
    }
}
