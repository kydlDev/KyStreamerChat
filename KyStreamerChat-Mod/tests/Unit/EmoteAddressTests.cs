// EmoteAddressTests.cs - unit tests of the addresses of the emote lists.

using KyStreamerChat.Features.Emotes.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the addresses of the emote lists.</summary>
[TestFixture]
internal class EmoteAddressTests
{
    [TestCase(EmoteService.Bttv, "", "https://api.betterttv.net/3/cached/emotes/global")]
    [TestCase(EmoteService.Bttv, "7", "https://api.betterttv.net/3/cached/users/twitch/7")]
    [TestCase(EmoteService.SevenTv, "", "https://7tv.io/v3/emote-sets/global")]
    [TestCase(EmoteService.SevenTv, "7", "https://7tv.io/v3/users/twitch/7")]
    [TestCase(EmoteService.Ffz, null, "https://api.frankerfacez.com/v1/set/global")]
    [TestCase(EmoteService.Ffz, "7", "https://api.frankerfacez.com/v1/room/id/7")]
    public void List_IsTheAddressOfTheService(EmoteService service, string twitchId, string expected)
    {
        Assert.That(EmoteAddresses.List(service, twitchId), Is.EqualTo(expected));
    }
}
