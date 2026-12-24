// TwitchTests.cs - unit tests of the Twitch lines and the channel name.

using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Twitch.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the Twitch lines and the channel name.</summary>
[TestFixture]
internal class TwitchTests
{
    private const string Said = "@badge-info=;color=#FF0000;display-name=Ann;id=m1;user-id=42 " +
                                ":ann!ann@ann.tmi.twitch.tv PRIVMSG #chan :hello : world";

    private static TwitchEvent Read(string line)
    {
        return TwitchEvents.From(IrcParser.Parse(line));
    }

    [Test]
    public void Parser_TakesALineApart()
    {
        IrcMessage irc = IrcParser.Parse(Said);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(irc.Command, Is.EqualTo("PRIVMSG"));
            Assert.That(irc.Sender, Is.EqualTo("ann"));
            Assert.That(irc.Text, Is.EqualTo("hello : world"));
            Assert.That(irc.Tag("id"), Is.EqualTo("m1"));
            Assert.That(irc.Tag("badge-info"), Is.Empty);
            Assert.That(irc.Tag("nothing"), Is.Empty);
        }
    }

    [Test]
    public void Parser_ReadsTheEscapesOfATag()
    {
        Assert.That(IrcParser.Parse(@"@a=x\sy\:z\\w\r\n\q;b=end\ PING").Tag("a"), Is.EqualTo("x y;z\\w\r\nq"));
        Assert.That(IrcParser.Parse(@"@b=end\ PING").Tag("b"), Is.EqualTo("end"));
    }

    [TestCase("PING :tmi.twitch.tv", "PING", "tmi.twitch.tv", "")]
    [TestCase(":tmi.twitch.tv 001 justinfan1 :Welcome, GLHF!", "001", "Welcome, GLHF!", "")]
    [TestCase(":ann!a@b JOIN #chan", "JOIN", "", "ann")]
    [TestCase("", "", "", "")]
    [TestCase(null, "", "", "")]
    [TestCase("@id=1", "", "", "")]
    [TestCase("@id=1 :only", "", "", "")]
    [TestCase("PRIVMSG #chan :", "PRIVMSG", "", "")]
    public void Parser_NeverTripsOverALine(string line, string command, string text, string sender)
    {
        IrcMessage irc = IrcParser.Parse(line);
        Assert.That(new[] { irc.Command, irc.Text, irc.Sender }, Is.EqualTo(new[] { command, text, sender }));
    }

    [Test]
    public void Message_CarriesEverythingTheBoxNeeds()
    {
        TwitchEvent said = Read(Said);
        ChatMessage message = said.Message;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(said.Kind, Is.EqualTo(TwitchEventKind.Message));
            Assert.That(message.Platform, Is.EqualTo(ChatPlatform.Twitch));
            Assert.That(message.Id, Is.EqualTo("m1"));
            Assert.That(message.UserId, Is.EqualTo("42"));
            Assert.That(message.Author, Is.EqualTo("Ann"));
            Assert.That(message.Colour, Is.EqualTo("#FF0000"));
            Assert.That(message.Text, Is.EqualTo("hello : world"));
        }
    }

    [Test]
    public void Message_WithoutADisplayName_UsesTheLogin()
    {
        Assert.That(Read(":bob!b@c PRIVMSG #chan :hi").Message.Author, Is.EqualTo("bob"));
    }

    [Test]
    public void Message_WrittenWithMe_LosesTheMarks()
    {
        Assert.That(Read(":bob!b@c PRIVMSG #chan :\u0001ACTION waves\u0001").Message.Text, Is.EqualTo("waves"));
    }

    [TestCase("@login=ann;target-msg-id=m1 :tmi.twitch.tv CLEARMSG #chan :hello", TwitchEventKind.MessageDeleted, "m1")]
    [TestCase("@ban-duration=1;target-user-id=42 :tmi.twitch.tv CLEARCHAT #chan :ann", TwitchEventKind.UserCleared,
        "42")]
    [TestCase("@room-id=7 :tmi.twitch.tv CLEARCHAT #chan", TwitchEventKind.ChatCleared, "")]
    [TestCase("@room-id=7;slow=0 :tmi.twitch.tv ROOMSTATE #chan", TwitchEventKind.Joined, "7")]
    [TestCase("PING :tmi.twitch.tv", TwitchEventKind.Ping, "tmi.twitch.tv")]
    [TestCase(":tmi.twitch.tv RECONNECT", TwitchEventKind.Reconnect, "")]
    [TestCase(":tmi.twitch.tv 001 x :Welcome", TwitchEventKind.Other, "001")]
    public void Events_SayWhatHappened(string line, TwitchEventKind kind, string subject)
    {
        TwitchEvent happened = Read(line);
        Assert.That(happened.Kind, Is.EqualTo(kind));
        Assert.That(happened.Subject, Is.EqualTo(subject));
        Assert.That(happened.Message, Is.Null);
    }

    [TestCase("MyChannel", "mychannel")]
    [TestCase("  #my_channel1 ", "my_channel1")]
    [TestCase("@name", "name")]
    [TestCase("https://www.twitch.tv/Name", "name")]
    [TestCase("twitch.tv/name/videos?x=1", "name")]
    [TestCase("twitch.tv/name?x=1", "name")]
    [TestCase("abcdefghijklmnopqrstuvwxy", "abcdefghijklmnopqrstuvwxy")]
    [TestCase("abcdefghijklmnopqrstuvwxyz", "")]
    [TestCase("az09_", "az09_")]
    [TestCase("two words", "")]
    [TestCase("n\u00e4me", "")]
    [TestCase("a\r\nJOIN", "")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Channel_IsFoundInWhatThePlayerTyped(string typed, string expected)
    {
        Assert.That(TwitchChannel.Name(typed), Is.EqualTo(expected));
    }
}
