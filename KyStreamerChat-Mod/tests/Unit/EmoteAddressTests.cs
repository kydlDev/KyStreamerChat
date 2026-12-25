// EmoteAddressTests.cs - unit tests of the addresses of the emote lists and of the icons the mod draws.

using System;
using System.Linq;
using System.Security.Cryptography;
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

    // the look the user approved on 2026-12-25: a change here is a change of the icons in the chat
    [TestCase(ChatIcon.Twitch, "nG89XN/1ELwkyrMLCddGTI6r+7iQb3KS6H4aKw7/1T4=")]
    [TestCase(ChatIcon.YouTube, "xTwCQDDFbco8VNWJJU6aflG+ImN8Q2LD8xglTR1BGas=")]
    [TestCase(ChatIcon.Kick, "F+ALRsu3pPw2LOL5g+EPp/hHQTyLIg1O/mgJxYuoQu4=")]
    [TestCase(ChatIcon.Subscriber, "fwy8a2/67rqPb84YuUqtuab8QxEaEF3LkYI7yyfZmdo=")]
    [TestCase(ChatIcon.Thanks, "z+uDA5ysV7VibC0e3f4jDm1hAA+LfpX6MeD3fu9UrRo=")]
    [TestCase(ChatIcon.Raid, "n8JZcZAP+6X7jVbttOf8GgLiaeK5puLhlAEgnadm34I=")]
    public void AnIcon_LooksAsApproved(ChatIcon icon, string expected)
    {
        using var hash = SHA256.Create();
        Assert.That(Convert.ToBase64String(hash.ComputeHash(IconArt.Draw(icon))), Is.EqualTo(expected));
    }

    [Test]
    public void TheIcons_DifferFromEachOther()
    {
        Assert.That(Enum.GetValues(typeof(ChatIcon)).Cast<ChatIcon>().Select(i => Convert.ToBase64String(
                IconArt.Draw(i))),
            Is.Unique);
    }
}
