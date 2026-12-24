// EmoteFeature.cs - keeps the emotes of BTTV, 7TV and FFZ for everybody and for the joined channel.

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Configuration;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Features.Twitch.Infrastructure;
using KyStreamerChat.Integrations.Unity;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     Keeps the emotes of BTTV, 7TV and FFZ: the ones for everybody and the ones of the joined channel. The lists of
///     the channel are loaded again every few minutes, so an emote the streamer adds appears during the game.
/// </summary>
internal sealed class EmoteFeature : IFeature
{
    internal const string FeatureId = "emotes";
    private const double SecondsBetweenReloads = 300d;
    private static readonly EmoteService[] Services = (EmoteService[])Enum.GetValues(typeof(EmoteService));
    private readonly IClock _clock;
    private readonly List<EmoteLoad> _loads = new();
    private double _reloadAt;
    private string _room = "";
    private FrameRunner _runner;

    internal EmoteFeature(EmoteBook book, IClock clock)
    {
        Book = book;
        Pictures = new EmotePictures(book);
        _clock = clock;
        Instance = this;
        ModLog.Verbose($"EmoteFeature: made, emotes={book.Count}");
    }

    internal static EmoteFeature Instance { get; private set; }

    internal EmoteBook Book { get; }
    internal EmotePictures Pictures { get; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(ModSettings.EnableEmotes);
        if (RuleLog.IsOn())
        {
            ModLog.Every("EmoteFeature.IsEnabled", RuleLog.DetailSeconds, $"EmoteFeature.IsEnabled: returns {enabled}");
        }

        return enabled;
    }

    public bool Start()
    {
        Load("");
        _runner = FrameRunner.Create("KyStreamerChat Emotes", Tick);
        ModLog.State("emotes", "stopped", "started", $"lists asked for {_loads.Count}");
        return _runner != null;
    }

    public bool Stop()
    {
        bool stopped = _runner == null || _runner.Stop();
        _runner = null;
        _loads.ForEach(l => l.Stop());
        _loads.Clear();
        _room = "";
        Book.Clear();
        Pictures.Clear();
        ModLog.State("emotes", "started", "stopped", $"runner stopped {stopped}");
        return stopped;
    }

    private void Tick()
    {
        double now = _clock.Now;
        string room = TwitchFeature.Instance.RoomId;
        if (room != _room)
        {
            _room = room;
            Book.ForgetChannel();
            _loads.FindAll(l => l.OfChannel).ForEach(l => l.Stop());
            _loads.RemoveAll(l => l.OfChannel);
            _reloadAt = now;
        }

        if (_room.Length > 0 && now >= _reloadAt && !_loads.Exists(l => l.OfChannel))
        {
            _reloadAt = now + SecondsBetweenReloads;
            Load(_room);
        }

        Collect(now);
        Pictures.Tick();
        if (RuleLog.IsOn())
        {
            ModLog.Every("EmoteFeature.Tick", RuleLog.DetailSeconds,
                $"EmoteFeature.Tick: room={_room}, loading={_loads.Count}, emotes={Book.Count}");
        }
    }

    private void Load(string room)
    {
        foreach (EmoteService service in Services)
        {
            _loads.Add(new EmoteLoad(service, room));
        }

        ModLog.Verbose($"EmoteFeature.Load: room={room}, loading={_loads.Count}");
    }

    private void Collect(double now)
    {
        for (int i = _loads.Count - 1; i >= 0; i--)
        {
            EmoteLoad load = _loads[i];
            if (load.Tick(now))
            {
                int kept = Book.Set(load.Service, load.OfChannel, load.Emotes);
                _loads.RemoveAt(i);
                ModLog.Info($"Emotes: {load.Service} {(load.OfChannel ? "channel" : "global")} - {kept}");
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("EmoteFeature.Collect", RuleLog.DetailSeconds, $"EmoteFeature.Collect: left={_loads.Count}");
        }
    }
}
