// EmoteAddresses.cs - where the three services give their emote lists.

using System;
using System.Collections.Generic;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Where the three services give their emote lists. None of them needs a login. <see cref="ChatPlatform.Game" />
///     stands for the emotes everybody may use, on every platform.
/// </summary>
internal static class EmoteAddresses
{
    // which service knows the channels of which platform
    private static readonly Dictionary<ChatPlatform, EmoteService[]> Known = new()
    {
        { ChatPlatform.Game, new[] { EmoteService.Ffz, EmoteService.Bttv, EmoteService.SevenTv } },
        { ChatPlatform.Twitch, new[] { EmoteService.Ffz, EmoteService.Bttv, EmoteService.SevenTv } },
        { ChatPlatform.YouTube, new[] { EmoteService.Bttv } },
        { ChatPlatform.Kick, new[] { EmoteService.SevenTv } }
    };

    internal static IReadOnlyList<EmoteService> ServicesFor(ChatPlatform platform)
    {
        bool isKnown = Known.TryGetValue(platform, out EmoteService[] known);
        EmoteService[] services = isKnown ? known : Array.Empty<EmoteService>();
        RuleLog.Verbose($"EmoteAddresses.ServicesFor: {platform} has {services.Length}");
        return services;
    }

    internal static string List(EmoteService service, ChatPlatform platform, string channelId)
    {
        bool ofChannel = platform != ChatPlatform.Game;
        string channel = $"users/{platform.ToString().ToLowerInvariant()}/{channelId}";
        string address = service switch
        {
            EmoteService.Bttv => "https://api.betterttv.net/3/cached/" + (ofChannel ? channel : "emotes/global"),
            EmoteService.SevenTv => "https://7tv.io/v3/" + (ofChannel ? channel : "emote-sets/global"),
            _ => "https://api.frankerfacez.com/v1/" + (ofChannel ? "room/id/" + channelId : "set/global")
        };
        RuleLog.Verbose($"EmoteAddresses.List: returns {address}");
        return address;
    }
}
