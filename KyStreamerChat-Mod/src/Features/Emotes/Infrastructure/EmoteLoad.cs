// EmoteLoad.cs - downloads one emote list and tries again when that fails.

using KydlCore.Common;
using KyStreamerChat.Core;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Integrations.Network;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     Downloads one emote list. When that fails it tries again by itself, after a longer wait each time. A service
///     that does not know the channel has no emotes for it.
/// </summary>
internal sealed class EmoteLoad
{
    private readonly string _address;
    private readonly RetryDelay _retry = new();
    private WebAsk<EmoteList> _ask;
    private double _startAt;

    internal EmoteLoad(EmoteService service, ChatPlatform owner, string channelId)
    {
        Service = service;
        Owner = owner;
        _address = EmoteAddresses.List(service, owner, channelId);
        ModLog.Verbose($"EmoteLoad: {service} of {owner}");
    }

    internal EmoteService Service { get; }

    /// Whose emotes: the platform of the channel, or Game for everybody's.
    internal ChatPlatform Owner { get; }

    /// The list, once Tick said it is there.
    internal EmoteList List { get; private set; } = new();

    /// Every frame. Returns whether the list is there.
    internal bool Tick(double now)
    {
        bool done = false;
        if (_ask == null && now >= _startAt)
        {
            _ask = new WebAsk<EmoteList>(new WebQuestion(_address), ReadList);
        }
        else if (_ask != null && _ask.Tick())
        {
            done = Use(_ask, now);
            _ask = null;
        }
        else
        {
            // still on its way, or it is not time for the next try yet
        }

        if (RuleLog.IsOn() && ModLog.IsDue($"EmoteLoad.Tick {_address}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"EmoteLoad.Tick {_address}", RuleLog.DetailSeconds,
                $"EmoteLoad.Tick: {_address}, done={done}");
        }

        return done;
    }

    /// Ends the download. Returns whether one was running.
    internal bool Stop()
    {
        bool running = _ask != null;
        _ask?.Stop();
        _ask = null;
        ModLog.Verbose($"EmoteLoad.Stop: {_address}, was running={running}");
        return running;
    }

    private bool Use(WebAsk<EmoteList> answered, double now)
    {
        bool done = answered.Answer != null || answered.Status == WebAsk<EmoteList>.NotFound;
        List = answered.Answer ?? List;
        if (!done)
        {
            double wait = _retry.Next();
            _startAt = now + wait;
            ModLog.State($"emote list {Service}", "loading", "failed", $"{answered.Problem}, next try in {wait:0} s");
        }

        ModLog.Verbose($"EmoteLoad.Use: {_address}, done={done}, emotes={List.Emotes.Count}");
        return done;
    }

    // runs in the background
    private EmoteList ReadList(byte[] answer)
    {
        JsonValue json = JsonReader.Read(answer);
        JsonValue set = json["emote_set"].Members == null ? json : json["emote_set"];
        var list = new EmoteList
        {
            SetId = Service == EmoteService.SevenTv ? set["id"].Text : "",
            Emotes = Service switch
            {
                EmoteService.Bttv => EmoteLists.Bttv(json),
                EmoteService.SevenTv => EmoteLists.SevenTv(json),
                _ => EmoteLists.Ffz(json)
            }
        };
        RuleLog.Verbose($"EmoteLoad.ReadList: {Service}, bytes={answer.Length}, returns {list.Emotes.Count}");
        return list;
    }
}
