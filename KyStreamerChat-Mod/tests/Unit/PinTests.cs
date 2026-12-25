// PinTests.cs - unit tests of whose messages are hidden and of the pinned gifts and donations.

using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of whose messages are hidden and of the pinned gifts and donations.</summary>
[TestFixture]
internal class PinTests
{
    private static ChatMessage Make(SupportKind kind, double at, string id = "")
    {
        return new ChatMessage { Platform = ChatPlatform.Kick, Support = kind, At = at, Id = id };
    }

    [TestCase("Nightbot", true)]
    [TestCase("StreamElements", true)]
    [TestCase("Sery_Bot", true)]
    [TestCase("@Kicklet", true)]
    [TestCase("nightbotfan", false)]
    [TestCase("Ann", false)]
    [TestCase("", false)]
    public void KnownBots_AreHidden(string author, bool expected)
    {
        ChatMessage message = new() { Author = author };
        Assert.That(HiddenNames.Hides(message, true, ""), Is.EqualTo(expected));
        Assert.That(HiddenNames.Hides(message, false, ""), Is.False, "the player wants to see bots");
    }

    [Test]
    public void ABotWithABadge_IsHidden_WhateverItsName()
    {
        Assert.That(HiddenNames.Hides(new ChatMessage { Author = "MyHelper", IsBot = true }, true, ""), Is.True);
    }

    [TestCase("SchnozeBot", true, true, true)]
    [TestCase("schnoze_bot", true, true, true)]
    [TestCase("SchnozeBot", true, false, false, Description = "the player wants to see bots")]
    [TestCase("Abbot", false, true, false, Description = "a viewer, not a moderator")]
    [TestCase("BotLover", true, true, false)]
    public void ABotOfTheChannel_IsAModeratorCalledBot(string author, bool moderator, bool hideBots, bool expected)
    {
        ChatMessage message = new() { Author = author, IsModerator = moderator };
        Assert.That(HiddenNames.Hides(message, hideBots, ""), Is.EqualTo(expected));
    }

    [TestCase("myhelper", true)]
    [TestCase(" Other , @My_Helper;", true)]
    [TestCase("helper", false)]
    [TestCase(",;", false)]
    public void NamesThePlayerTyped_AreHidden(string typed, bool expected)
    {
        Assert.That(HiddenNames.Hides(new ChatMessage { Author = "MyHelper" }, false, typed), Is.EqualTo(expected));
        Assert.That(HiddenNames.Hides(new ChatMessage(), false, typed), Is.False, "a message without a name");
    }

    [Test]
    public void ADonation_IsNeverHidden()
    {
        ChatMessage message = new() { Author = "Nightbot", Support = SupportKind.Money };
        Assert.That(HiddenNames.Hides(message, true, "nightbot"), Is.False);
    }

    [Test]
    public void ADonation_IsPinned_OnceItLeftTheBox_AndOnlyForAWhile()
    {
        ChatLog log = new();
        ChatMessage donation = Make(SupportKind.Money, 10d);
        log.Add(donation);
        log.Add(Make(SupportKind.None, 11d));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PinRules.Choose(log, false, 0, 12d, 30d), Is.Empty, "still in the box");
            Assert.That(PinRules.Choose(log, false, 1, 12d, 30d), Is.EqualTo(new[] { donation }));
            Assert.That(PinRules.Choose(log, false, 1, 39.9d, 30d), Has.Count.EqualTo(1));
            Assert.That(PinRules.Choose(log, false, 1, 40d, 30d), Is.Empty, "its time is over");
        }
    }

    [Test]
    public void ADonation_StaysPinned_WhenTheLogIsFull()
    {
        ChatLog log = new();
        log.SetCapacity(2);
        log.Add(Make(SupportKind.Gifted, 0d, "g"));
        for (int i = 0; i < 5; i++)
        {
            log.Add(Make(SupportKind.None, 1d));
        }

        Assert.That(PinRules.Choose(log, false, 0, 2d, 30d).Single().Id, Is.EqualTo("g"));
        Assert.That(log.Has(ChatPlatform.Kick, "g"), Is.True, "the second part of a big gift is still known");
        log.RemoveMessage(ChatPlatform.Kick, "g");
        Assert.That(PinRules.Choose(log, false, 0, 2d, 30d), Is.Empty, "a moderator removed it");
    }

    [Test]
    public void OnlyTheNewestDonations_ArePinned_AndNoSubscriptions()
    {
        ChatLog log = new();
        log.Add(Make(SupportKind.Subscribed, 0d));
        for (int i = 0; i < PinRules.Most + 2; i++)
        {
            log.Add(Make(SupportKind.Bits, 1d, i.ToString()));
        }

        log.Add(new ChatMessage { Platform = ChatPlatform.Game });
        Assert.That(PinRules.Choose(log, false, 100, 2d, 30d).Select(m => m.Id),
            Is.EqualTo(new[] { "2", "3", "4", "5", "6" }));
        Assert.That(PinRules.Choose(log, false, 3, 2d, 30d).Select(m => m.Id), Is.EqualTo(new[] { "0", "1" }));
    }

    [Test]
    public void ARaid_AndDonations_DoNotGetInEachOthersWay()
    {
        ChatLog log = new();
        log.Add(Make(SupportKind.Raid, 0d, "raid"));
        for (int i = 0; i < 40; i++)
        {
            log.Add(Make(SupportKind.Bits, 0d, i.ToString()));
            log.Add(Make(SupportKind.Subscribed, 0d));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(PinRules.Choose(log, true, 100, 1d, 30d).Single().Id, Is.EqualTo("raid"));
            Assert.That(PinRules.Choose(log, false, 100, 1d, 30d), Has.Count.EqualTo(PinRules.Most));
            Assert.That(PinRules.Choose(log, false, 100, 1d, 30d).Select(m => m.Support),
                Is.All.EqualTo(SupportKind.Bits));
            Assert.That(PinRules.Choose(log, true, 100, 1d, 0d), Is.Empty, "raids are not pinned, donations may be");
        }
    }

    [Test]
    public void OnlyTheNewestSupport_IsRemembered()
    {
        ChatLog log = new();
        for (int i = 0; i < 30; i++)
        {
            log.Add(Make(SupportKind.Bits, 1d, i.ToString()));
        }

        Assert.That(log.Support, Has.Count.EqualTo(20));
        Assert.That(log.Support.Last().Id, Is.EqualTo("29"));
    }
}
