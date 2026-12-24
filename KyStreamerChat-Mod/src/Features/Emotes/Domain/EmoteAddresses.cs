// EmoteAddresses.cs - where the three services give their emote lists.

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>Where the three services give their emote lists. None of them needs a login.</summary>
internal static class EmoteAddresses
{
    /// The list for everybody, or the one of a Twitch channel when its id is given.
    internal static string List(EmoteService service, string twitchId)
    {
        bool ofChannel = !string.IsNullOrEmpty(twitchId);
        string address = service switch
        {
            EmoteService.Bttv => "https://api.betterttv.net/3/cached/" +
                                 (ofChannel ? "users/twitch/" + twitchId : "emotes/global"),
            EmoteService.SevenTv => "https://7tv.io/v3/" +
                                    (ofChannel ? "users/twitch/" + twitchId : "emote-sets/global"),
            _ => "https://api.frankerfacez.com/v1/" + (ofChannel ? "room/id/" + twitchId : "set/global")
        };
        RuleLog.Verbose($"EmoteAddresses.List: returns {address}");
        return address;
    }
}
