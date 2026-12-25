// ChatLogTests.cs - unit tests of the message list and the text the chat box shows.

using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the message list and the text the chat box shows.</summary>
[TestFixture]
public class ChatLogTests
{
    private const string Ann = "<link=\"name\"><color=#FFFFFF><b>Ann</b></color>:</link> ";

    private static ChatMessage Message(string text, ChatPlatform platform = ChatPlatform.Twitch, string id = "",
        string user = "", double at = 0d)
    {
        return new ChatMessage
        {
            Platform = platform,
            Id = id,
            UserId = user,
            Author = "Ann",
            Colour = "#FFFFFF",
            Text = text,
            At = at
        };
    }

    [Test]
    public void Add_KeepsTheOrder_AndCountsTheChange()
    {
        ChatLog log = new();
        Assert.That(log.Add(Message("a")), Is.EqualTo(1));
        Assert.That(log.Add(Message("b")), Is.EqualTo(2));
        Assert.That(log.Messages[0].Text + log.Messages[1].Text, Is.EqualTo("ab"));
        Assert.That(log.Version, Is.EqualTo(2));
    }

    [Test]
    public void Add_WithoutAMessage_IsAMistake()
    {
        Assert.That(() => new ChatLog().Add(null), Throws.ArgumentNullException);
    }

    [Test]
    public void Add_DropsTheOldestOverTheLimit()
    {
        ChatLog log = new();
        log.SetCapacity(2);
        log.Add(Message("a"));
        log.Add(Message("b"));
        Assert.That(log.Add(Message("c")), Is.EqualTo(2));
        Assert.That(log.Messages[0].Text, Is.EqualTo("b"));
    }

    [Test]
    public void SetCapacity_DropsNow_AndNeverGoesBelowOne()
    {
        ChatLog log = new();
        log.Add(Message("a"));
        log.Add(Message("b"));
        int version = log.Version;
        Assert.That(log.SetCapacity(0), Is.EqualTo(1));
        Assert.That(log.Version, Is.GreaterThan(version));
        Assert.That(log.Messages[0].Text, Is.EqualTo("b"));
    }

    [Test]
    public void SetCapacity_ThatFits_ChangesNothing()
    {
        ChatLog log = new();
        log.Add(Message("a"));
        int version = log.Version;
        Assert.That(log.SetCapacity(1), Is.Zero);
        Assert.That(log.Version, Is.EqualTo(version));
    }

    [Test]
    public void RemoveMessage_TakesOnlyThatMessageOfThatPlatform()
    {
        ChatLog log = new();
        log.Add(Message("twitch", id: "7"));
        log.Add(Message("kick", ChatPlatform.Kick, "7"));
        log.Add(Message("other", id: "8"));
        int version = log.Version;
        Assert.That(log.RemoveMessage(ChatPlatform.Twitch, "7"), Is.EqualTo(1));
        Assert.That(log.Messages, Has.Count.EqualTo(2));
        Assert.That(log.Version, Is.EqualTo(version + 1));
    }

    [Test]
    public void RemoveMessage_ThatIsGoneAlready_ChangesNothing()
    {
        ChatLog log = new();
        log.Add(Message("a", id: "1"));
        int version = log.Version;
        Assert.That(log.RemoveMessage(ChatPlatform.Twitch, "2"), Is.Zero);
        Assert.That(log.Version, Is.EqualTo(version));
    }

    [Test]
    public void RemoveUser_TakesAllOfThatUser()
    {
        ChatLog log = new();
        log.Add(Message("a", user: "5"));
        log.Add(Message("b", user: "6"));
        log.Add(Message("c", user: "5"));
        log.Add(Message("d", ChatPlatform.Kick, user: "5"));
        Assert.That(log.RemoveUser(ChatPlatform.Twitch, "5"), Is.EqualTo(2));
        Assert.That(log.Messages, Has.Count.EqualTo(2));
    }

    [Test]
    public void RemovePlatform_LeavesTheOthers()
    {
        ChatLog log = new();
        log.Add(Message("a"));
        log.Add(Message("b", ChatPlatform.YouTube));
        Assert.That(log.RemovePlatform(ChatPlatform.Twitch), Is.EqualTo(1));
        Assert.That(log.Messages[0].Platform, Is.EqualTo(ChatPlatform.YouTube));
    }

    [Test]
    public void Lines_ShowNameColourAndText_OnePerLine()
    {
        ChatLog log = new();
        log.Add(Message("hi"));
        log.Add(Message("there"));
        Assert.That(ChatLines.Build(log.Messages, false),
            Is.EqualTo(Ann + "hi\n" + Ann + "there"));
    }

    [Test]
    public void Lines_MarkAMessageForTheStreamer()
    {
        ChatMessage message = Message("hi", ChatPlatform.Twitch);
        message.IsForStreamer = true;
        ChatLog log = new();
        log.Add(message);
        Assert.That(ChatLines.Build(log.Messages, false), Does.StartWith("<link=\"streamer\"><color="));
    }

    [TestCase("", "gifted 5</link> ")]
    [TestCase("hi", "gifted 5:</link> hi")]
    public void Lines_SayWhatAViewerDidForTheStreamer(string text, string end)
    {
        ChatMessage message = Message(text, ChatPlatform.Twitch);
        message.Support = SupportKind.Gifted;
        message.IsForStreamer = true;
        ChatLog log = new();
        log.Add(message);
        string line = ChatLines.Build(log.Messages, false, null, null, _ => "gifted 5");
        Assert.That(line, Does.StartWith("<link=\"support\"><color=").And.EndsWith("</b></color> " + end));
    }

    [TestCase(SupportKind.Raid, "raid")]
    [TestCase(SupportKind.Money, "support")]
    [TestCase(SupportKind.Subscribed, "support")]
    [TestCase(SupportKind.None, "name")]
    public void Lines_MarkRaidsAndDonationsDifferently(object kind, string link)
    {
        ChatLog log = new();
        log.Add(new ChatMessage { Platform = ChatPlatform.Kick, Author = "Ann", Support = (SupportKind)kind });
        Assert.That(ChatLines.Build(log.Messages, false), Does.StartWith($"<link=\"{link}\">"));
    }

    [Test]
    public void Has_FindsAGiftByItsId()
    {
        ChatLog log = new();
        log.Add(new ChatMessage { Platform = ChatPlatform.Kick, Id = "g1", Support = SupportKind.Gifted });
        log.Add(new ChatMessage { Platform = ChatPlatform.Kick });
        Assert.That(log.Has(ChatPlatform.Kick, "g1"), Is.True);
        Assert.That(log.Has(ChatPlatform.Twitch, "g1"), Is.False);
        Assert.That(log.Has(ChatPlatform.Kick, ""), Is.False, "no id says nothing");
    }

    [Test]
    public void Lines_ShowTheIconsBeforeTheName()
    {
        ChatLog log = new();
        log.Add(Message("hi", ChatPlatform.Kick));
        Assert.That(ChatLines.Build(log.Messages, false, m => $"[{m.Platform}] "), Does.StartWith("[Kick] " +
            "<link=\"name\"><color="));
    }

    [Test]
    public void Lines_ShowTheGameChatOnlyWhenAsked_AsTheGameWroteIt()
    {
        ChatLog log = new();
        log.Add(Message("<color=orange>Bob</color>: hey", ChatPlatform.Game));
        log.Add(Message("hi"));
        Assert.That(ChatLines.Build(log.Messages, false), Does.Not.Contain("Bob"));
        Assert.That(ChatLines.Build(log.Messages, true), Does.StartWith("<color=orange>Bob</color>: hey\n"));
    }

    [Test]
    public void NewestAt_IsTheNewestShownMessage()
    {
        ChatLog log = new();
        Assert.That(ChatLines.NewestAt(log.Messages, true), Is.EqualTo(double.NegativeInfinity));
        log.Add(Message("a", at: 3d));
        log.Add(Message("b", at: 5d));
        log.Add(Message("c", ChatPlatform.Game, at: 9d));
        Assert.That(ChatLines.NewestAt(log.Messages, false), Is.EqualTo(5d));
        Assert.That(ChatLines.NewestAt(log.Messages, true), Is.EqualTo(9d));
    }
}
