// EmoteLists.cs - reads the emote lists the three services send.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Json;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Reads the emote lists the three services send. All three give a still picture as PNG and an animation as GIF,
///     without a login. The pictures are the double size, which stays sharp with a big text.
/// </summary>
internal static class EmoteLists
{
    private const int SevenTvActiveOnTop = 1;
    private const int SevenTvOnTop = 256;

    /// BTTV: the global list is a plain list, a channel has its own emotes and shared ones.
    internal static List<ChatEmote> Bttv(JsonValue answer)
    {
        var emotes = answer.Items.Concat(answer["channelEmotes"].Items).Concat(answer["sharedEmotes"].Items)
            .Select(BttvEmote).Where(IsUsable).ToList();
        RuleLog.Verbose($"EmoteLists.Bttv: returns {emotes.Count}");
        return emotes;
    }

    /// One BTTV emote; the live messages carry the same shape.
    internal static ChatEmote BttvEmote(JsonValue one)
    {
        string id = one["id"].Text;
        string address = $"https://cdn.betterttv.net/emote/{id}/2x";
        bool moves = one["animated"].IsTrue || one["imageType"].Text == "gif";
        if (RuleLog.Due("EmoteLists.BttvEmote", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EmoteLists.BttvEmote", RuleLog.DetailSeconds, $"EmoteLists.BttvEmote: {id}, moves={moves}");
        }

        return new ChatEmote
        {
            Service = EmoteService.Bttv,
            Id = id,
            Name = one["code"].Text,
            StillPicture = address + ".png",
            MovingPicture = moves ? address + ".gif" : ""
        };
    }

    /// 7TV: a set of emotes, or the answer for a channel, which has its set inside.
    internal static List<ChatEmote> SevenTv(JsonValue answer)
    {
        JsonValue set = answer["emote_set"].Members == null ? answer : answer["emote_set"];
        var emotes = set["emotes"].Items.Select(SevenTvEmote).Where(IsUsable).ToList();
        RuleLog.Verbose($"EmoteLists.SevenTv: returns {emotes.Count}, set={set["id"].Text}");
        return emotes;
    }

    /// One 7TV emote; the live messages carry the same shape.
    internal static ChatEmote SevenTvEmote(JsonValue one)
    {
        string id = one["id"].Text;
        string address = $"https://cdn.7tv.app/emote/{id}/2x";
        bool moves = one["data"]["animated"].IsTrue;
        bool onTop = (Number(one["flags"]) & SevenTvActiveOnTop) != 0 ||
                     (Number(one["data"]["flags"]) & SevenTvOnTop) != 0;
        if (RuleLog.Due("EmoteLists.SevenTvEmote", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EmoteLists.SevenTvEmote", RuleLog.DetailSeconds,
                $"EmoteLists.SevenTvEmote: {id}, moves={moves}, onTop={onTop}");
        }

        return new ChatEmote
        {
            Service = EmoteService.SevenTv,
            Id = id,
            Name = one["name"].Text,
            StillPicture = address + (moves ? "_static.png" : ".png"),
            MovingPicture = moves ? address + ".gif" : "",
            OnTop = onTop
        };
    }

    /// FFZ: named sets. The global answer lists more sets than everybody may use: only its default ones count.
    internal static List<ChatEmote> Ffz(JsonValue answer)
    {
        var allowed = new HashSet<string>(answer["default_sets"].Items.Select(i => i.Text));
        IEnumerable<KeyValuePair<string, JsonValue>> sets = answer["set" +
                                                                   "s"].Members ?? new Dictionary<string, JsonValue>();
        var emotes = sets.Where(s => allowed.Count == 0 || allowed.Contains(s.Key))
            .SelectMany(s => s.Value["emoticons"].Items).Select(FfzEmote).Where(IsUsable).ToList();
        RuleLog.Verbose($"EmoteLists.Ffz: returns {emotes.Count}, default sets={allowed.Count}");
        return emotes;
    }

    private static ChatEmote FfzEmote(JsonValue one)
    {
        string id = one["id"].Text;
        bool moves = one["animated"].Members != null;
        if (RuleLog.Due("EmoteLists.FfzEmote", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EmoteLists.FfzEmote", RuleLog.DetailSeconds, $"EmoteLists.FfzEmote: {id}, moves={moves}");
        }

        return new ChatEmote
        {
            Service = EmoteService.Ffz,
            Id = id,
            Name = one["name"].Text,
            StillPicture = $"https://cdn.frankerfacez.com/emote/{id}/2",
            MovingPicture = moves ? $"https://cdn.frankerfacez.com/emote/{id}/animated/2.gif" : ""
        };
    }

    // the id becomes part of an address: letters and digits only
    private static bool IsUsable(ChatEmote emote)
    {
        bool usable = emote.Name.Length > 0 && emote.Id.Length > 0 && emote.Id.All(char.IsLetterOrDigit);
        if (RuleLog.Due("EmoteLists.IsUsable", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EmoteLists.IsUsable", RuleLog.DetailSeconds, $"EmoteLists.IsUsable: {emote.Id} is {usable}");
        }

        return usable;
    }

    private static int Number(JsonValue value)
    {
        int number = int.TryParse(value.Text, out int read) ? read : 0;
        if (RuleLog.Due("EmoteLists.Number", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EmoteLists.Number", RuleLog.DetailSeconds, $"EmoteLists.Number: returns {number}");
        }

        return number;
    }
}
