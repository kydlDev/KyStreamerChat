// EmoteAddressTests.cs - unit tests of the addresses of the emote lists and of the icons the mod draws.

using System;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the addresses of the emote lists and of the icons the mod draws.</summary>
[TestFixture]
internal class EmoteAddressTests
{
    [TestCase(EmoteService.Bttv, ChatPlatform.Game, "https://api.betterttv.net/3/cached/emotes/global")]
    [TestCase(EmoteService.Bttv, ChatPlatform.Twitch, "https://api.betterttv.net/3/cached/users/twitch/7")]
    [TestCase(EmoteService.Bttv, ChatPlatform.YouTube, "https://api.betterttv.net/3/cached/users/youtube/7")]
    [TestCase(EmoteService.SevenTv, ChatPlatform.Game, "https://7tv.io/v3/emote-sets/global")]
    [TestCase(EmoteService.SevenTv, ChatPlatform.Kick, "https://7tv.io/v3/users/kick/7")]
    [TestCase(EmoteService.Ffz, ChatPlatform.Game, "https://api.frankerfacez.com/v1/set/global")]
    [TestCase(EmoteService.Ffz, ChatPlatform.Twitch, "https://api.frankerfacez.com/v1/room/id/7")]
    public void List_IsTheAddressOfTheService(EmoteService service, ChatPlatform platform, string expected)
    {
        Assert.That(EmoteAddresses.List(service, platform, "7"), Is.EqualTo(expected));
    }

    [TestCase(ChatPlatform.Twitch, new[] { EmoteService.Ffz, EmoteService.Bttv })]
    [TestCase(ChatPlatform.YouTube, new[] { EmoteService.Bttv })]
    [TestCase(ChatPlatform.Kick, new EmoteService[0], Description = "7TV tells it at once")]
    [TestCase(ChatPlatform.Game, new EmoteService[0], Description = "the ones for everybody hardly ever change")]
    public void WithoutNews_AreTheServicesToAskAgain(ChatPlatform platform, EmoteService[] expected)
    {
        Assert.That(EmoteAddresses.WithoutNews(platform), Is.EqualTo(expected));
    }

    [Test]
    public void EveryPlatform_HasAService()
    {
        Assert.That(Enum.GetValues(typeof(ChatPlatform)).Cast<ChatPlatform>().Select(p => EmoteAddresses.ServicesFor(p)
                .Count),
            Is.All.GreaterThan(0));
        Assert.That(EmoteAddresses.ServicesFor((ChatPlatform)99), Is.Empty);
    }

    [Test]
    public void EveryIcon_IsDrawn_WithClearCorners([Values] ChatIcon icon)
    {
        byte[] pixels = IconArt.Draw(icon);
        int middle = (IconArt.Side / 2 * IconArt.Side + IconArt.Side / 2) * 4;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pixels, Has.Length.EqualTo(IconArt.Side * IconArt.Side * 4));
            Assert.That(pixels[3], Is.Zero, "the corner is see-through");
            Assert.That(pixels[middle + 3], Is.EqualTo(255), "the middle is solid");
            Assert.That(Enumerable.Range(0, pixels.Length / 4).Select(i => (pixels[i * 4], pixels[i * 4 + 1]))
                    .Distinct().Count(),
                Is.GreaterThan(2), "badge and letter differ");
        }
    }

    [Test]
    public void TheIcons_DifferFromEachOther()
    {
        Assert.That(Enum.GetValues(typeof(ChatIcon)).Cast<ChatIcon>().Select(i => Convert.ToBase64String(
                IconArt.Draw(i))),
            Is.Unique);
    }
}
