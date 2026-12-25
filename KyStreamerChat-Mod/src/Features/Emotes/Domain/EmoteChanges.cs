// EmoteChanges.cs - reads the live messages of 7TV and BTTV about emotes that come and go.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Json;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Reads the live messages of 7TV and BTTV about emotes that come and go, and writes what asks for them.
/// </summary>
internal static class EmoteChanges
{
    internal const string SevenTvAddress = "wss://events.7tv.io/v3";
    internal const string BttvAddress = "wss://sockets.betterttv.net/ws";

    internal static string SevenTvAsk(string setId)
    {
        string ask = $"{{\"op\":35,\"d\":{{\"type\":\"emote_set.update\",\"condition\":{{\"object_id\":\"{setId}" +
                     $"\"}}}}}}";
        RuleLog.Verbose($"EmoteChanges.SevenTvAsk: returns {ask}");
        return ask;
    }

    internal static string BttvAsk(string twitchId)
    {
        string ask = $"{{\"name\":\"join_channel\",\"data\":{{\"name\":\"twitch:{twitchId}\"}}}}";
        RuleLog.Verbose($"EmoteChanges.BttvAsk: returns {ask}");
        return ask;
    }

    internal static List<EmoteChange> SevenTv(JsonValue message)
    {
        JsonValue body = message["d"]["type"].Text == "emote_set.update" ? message["d"]["body"] : JsonValue.None;
        string set = body["id"].Text;
        var changes = body["pulled"].Items.Where(IsEmote).Select(p => p["old_value"]["id"].Text)
            .Select(id => new EmoteChange { Service = EmoteService.SevenTv, Source = set, Id = id }).ToList();
        changes.AddRange(body["pushed"].Items.Concat(body["updated"].Items).Where(IsEmote)
            .Select(p => EmoteLists.SevenTvEmote(p["value"])).Where(e => e.Id.Length > 0 && e.Name.Length > 0)
            .Select(e => new EmoteChange { Service = EmoteService.SevenTv, Source = set, Id = e.Id, Added = e }));
        RuleLog.Verbose($"EmoteChanges.SevenTv: set={set}, returns {changes.Count}");
        return changes;
    }

    internal static List<EmoteChange> Bttv(JsonValue message)
    {
        var changes = new List<EmoteChange>();
        JsonValue data = message["data"];
        var change = new EmoteChange { Service = EmoteService.Bttv, Source = data["channel"].Text };
        switch (message["name"].Text)
        {
            case "emote_create":
                change.Added = EmoteLists.BttvEmote(data["emote"]);
                change.Id = change.Added.Id;
                changes.Add(change);
                break;
            case "emote_update":
                change.Id = data["emote"]["id"].Text;
                change.NewName = data["emote"]["code"].Text;
                changes.Add(change);
                break;
            case "emote_delete":
                change.Id = data["emoteId"].Text;
                changes.Add(change);
                break;
            default:
                RuleLog.Verbose($"EmoteChanges.Bttv: nothing to do for {message["name"].Text}");
                break;
        }

        RuleLog.Verbose($"EmoteChanges.Bttv: channel={change.Source}, returns {changes.Count}");
        return changes;
    }

    private static bool IsEmote(JsonValue part)
    {
        RuleLog.Verbose($"EmoteChanges.IsEmote: key={part["key"].Text}");
        return part["key"].Text == "emotes";
    }
}
