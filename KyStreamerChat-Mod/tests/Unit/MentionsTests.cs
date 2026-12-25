// MentionsTests.cs - unit tests of the messages for the streamer and of the texts on the Status page.

using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Ui;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the messages for the streamer and of the texts on the Status page.</summary>
[TestFixture]
internal class MentionsTests
{
    [TestCase("@mychannel hello", "mychannel", true)]
    [TestCase("hello @MyChannel!", "mychannel", true)]
    [TestCase("hey,@mychannel", "mychannel", true)]
    [TestCase("@my_name hi", "my-name", true)]
    [TestCase("@Handle hi", "@handle", true)]
    [TestCase("mychannel is live", "mychannel", false)]
    [TestCase("@mychannel2 hello", "mychannel", false)]
    [TestCase("@mychannel-fan hello", "mychannel", false)]
    [TestCase("@other hello", "mychannel", false)]
    [TestCase("@ hello", "", false)]
    [TestCase("@axb hello", "a.b", false)]
    public void ATag_MeansTheStreamer(string text, string channel, bool expected)
    {
        Assert.That(Mentions.IsForStreamer(new ChatMessage { Text = text }, channel), Is.EqualTo(expected));
    }

    [TestCase("MyChannel", true)]
    [TestCase("mychannel2", false)]
    [TestCase("notmychannel", false)]
    [TestCase("", false)]
    public void AnAnswerToTheStreamer_IsMeantForTheStreamer(string answered, bool expected)
    {
        ChatMessage message = new() { Text = "yes", ReplyTo = answered };
        Assert.That(Mentions.IsForStreamer(message, "mychannel"), Is.EqualTo(expected));
    }

    [TestCase(false, "x", "", false, "", "off")]
    [TestCase(true, " ", "", false, "", "no_channel")]
    [TestCase(true, "two words", "", false, "", "bad_name")]
    [TestCase(true, "x", "x", true, "", "open")]
    [TestCase(true, "x", "x", false, "", "opening")]
    [TestCase(true, "x", "x", false, StatusText.NotLive, "not_live")]
    [TestCase(true, "x", "x", false, StatusText.NoChat, "no_chat")]
    [TestCase(true, "x", "x", false, StatusText.NoSuchChannel, "no_such_channel")]
    [TestCase(true, "x", "x", false, "timeout", "failed")]
    public void Status_SaysWhatWorks(bool on, string typed, string channel, bool open, string problem, string expected)
    {
        string key = StatusText.Key(on, typed, channel, open, problem);
        Assert.That(key, Is.EqualTo("kystreamerchat_status_" + expected));
        Assert.That(UiText.En.Keys, Does.Contain(key));
    }

    [Test]
    public void EveryKindOfSupport_HasATextOfItsOwn([Values] SupportKind kind, [Values] ChatPlatform platform,
        [Values(0, 1, 5)] int count)
    {
        string key = SupportText.Key(new ChatMessage { Platform = platform, Support = kind, SupportCount = count });
        Assert.That(key, kind == SupportKind.None ? Is.Empty : Is.AnyOf(UiText.En.Keys.Cast<object>().ToArray()));
    }

    [TestCase(ChatPlatform.Twitch, 1, "gifted 1 subscription")]
    [TestCase(ChatPlatform.Kick, 20, "gifted 20 subscriptions")]
    [TestCase(ChatPlatform.YouTube, 5, "gifted 5 memberships")]
    public void AGift_SaysHowMany(ChatPlatform platform, int count, string expected)
    {
        ChatMessage gift = new() { Platform = platform, Support = SupportKind.Gifted, SupportCount = count };
        Assert.That(UiText.En[SupportText.Key(gift)].Replace("{0}", SupportText.Value(gift)), Is.EqualTo(expected));
    }

    [TestCase(0, "kystreamerchat_support_raid")]
    [TestCase(1, "kystreamerchat_support_raid")]
    [TestCase(120, "kystreamerchat_support_raid_viewers")]
    public void ARaid_SaysThePlatform_AndTheViewers(int viewers, string expected)
    {
        string key = SupportText.Key(new ChatMessage { Support = SupportKind.Raid, SupportCount = viewers });
        Assert.That(key, Is.EqualTo(expected));
        Assert.That(UiText.En[key], Does.Contain("{1}"));
    }

    [Test]
    public void AnAmount_CannotCarryFormatting()
    {
        Assert.That(SupportText.Value(new ChatMessage { SupportAmount = "<size=900>" }), Does.StartWith("<noparse><</" +
            "noparse>"));
    }

    [Test]
    public void EveryText_IsOnlyThereOnce_AndIsNotEmpty()
    {
        Assert.That(UiText.En.Values, Is.All.Not.Empty);
        Assert.That(UiText.En.Keys.All(k => k.StartsWith("kystreamerchat_")), Is.True);
    }
}
