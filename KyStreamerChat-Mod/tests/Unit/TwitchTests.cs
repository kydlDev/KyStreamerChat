// TwitchTests.cs - unit tests of the Twitch lines and the channel name.

using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Twitch.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the Twitch lines and the channel name.</summary>
[TestFixture]
internal class TwitchTests
{
    private const string Said = "@badge-info=;color=#FF0000;display-name=Ann;id=m1;user-id=42 " +
                                ":ann!ann@ann.tmi.twitch.tv PRIVMSG #chan :hello : world";

    private static ChatEvent Read(string line)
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
        ChatEvent said = Read(Said);
        ChatMessage message = said.Message;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(said.Kind, Is.EqualTo(ChatEventKind.Message));
            Assert.That(message.Platform, Is.EqualTo(ChatPlatform.Twitch));
            Assert.That(message.Id, Is.EqualTo("m1"));
            Assert.That(message.UserId, Is.EqualTo("42"));
            Assert.That(message.Author, Is.EqualTo("Ann"));
            Assert.That(message.Colour, Is.EqualTo("#FF0000"));
            Assert.That(message.Text, Is.EqualTo("hello : world"));
        }
    }

    [Test]
    public void Message_KnowsTwitchsOwnEmotes_AndTheModerator()
    {
        ChatMessage message = Read("@mod=1;emotes=9:3-4/25:6-10,12-16 :a!a@a PRIVMSG #c :\U0001F600 x<3 Kappa " +
                                   "Kappa").Message;
        Assert.That(message.Emotes, Has.Count.EqualTo(2));
        Assert.That(message.Emotes["<3"], Is.EqualTo("https://static-cdn.jtvnw.net/emoticons/v2/9/default/dark/2.0"));
        Assert.That(message.Emotes.Keys, Does.Contain("Kappa"));
        Assert.That(message.IsModerator, Is.True);
    }

    [TestCase("subscriber=1;badges=subscriber/12", true)]
    [TestCase("subscriber=0;badges=founder/0", true)]
    [TestCase("subscriber=0;badges=premium/1", false)]
    [TestCase("color=", false)]
    public void Message_KnowsASubscriber(string tags, bool expected)
    {
        Assert.That(Read($"@{tags} :a!a@a PRIVMSG #c :hi").Message.IsSubscriber, Is.EqualTo(expected));
    }

    [Test]
    public void WhatAViewerWritesWithASubscription_IsAMessage()
    {
        ChatEvent said = Read("@display-name=Ann;login=ann;msg-id=resub;subscriber=1 :tmi.twitch.tv USERNOTICE #c :a " +
                              "year!");
        Assert.That(said.Kind, Is.EqualTo(ChatEventKind.Message));
        Assert.That(new[] { said.Message.Author, said.Message.Text }, Is.EqualTo(new[] { "Ann", "a year!" }));
        Assert.That(Read("@login=ann :tmi.twitch.tv USERNOTICE #c :hi").Message.Author, Is.EqualTo("ann"));
        Assert.That(Read("@login=ann;msg-id=unraid :tmi.twitch.tv USERNOTICE " +
                         "#c").Kind, Is.EqualTo(ChatEventKind.Other));
    }

    [TestCase("msg-id=sub;msg-param-cumulative-months=1", "Subscribed 1")]
    [TestCase("msg-id=resub;msg-param-cumulative-months=25", "Subscribed 25")]
    [TestCase("msg-id=giftpaidupgrade", "Subscribed 1")]
    [TestCase("msg-id=raid;msg-param-viewerCount=1500", "Raid 1,500")]
    [TestCase("msg-id=submysterygift;msg-param-mass-gift-count=20;msg-param-community-gift-id=7", "Gifted 20")]
    [TestCase("msg-id=subgift;msg-param-gift-months=1", "Gifted 1")]
    [TestCase("msg-id=charitydonation;msg-param-donation-amount=1234;msg-param-exponent=2;msg-param-donation-currency" +
              "=EUR",
        "Money 12.34 EUR")]
    public void WhatAViewerDoesForTheStreamer_IsAMessage(string tags, string expected)
    {
        ChatEvent happened = Read($"@login=ann;{tags} :tmi.twitch.tv USERNOTICE #c");
        ChatMessage message = happened.Message;
        Assert.That(happened.Kind, Is.EqualTo(ChatEventKind.Message));
        Assert.That($"{message.Support} {SupportText.Value(message)}", Is.EqualTo(expected));
        Assert.That(message.IsSubscriber, Is.EqualTo(message.Support == SupportKind.Subscribed));
    }

    [Test]
    public void EverybodyWhoGotAGift_IsNotShown()
    {
        ChatEvent got = Read("@login=ann;msg-id=subgift;msg-param-community-gift-id=7 :tmi.twitch.tv USERNOTICE #c");
        Assert.That(got.Kind, Is.EqualTo(ChatEventKind.Other));
    }

    [TestCase("Cheer100 great stream", "great stream")]
    [TestCase("cheer50 Cheer50", "")]
    [TestCase("cheerful Cheer100", "cheerful")]
    public void Bits_AreADonation(string typed, string shown)
    {
        ChatMessage message = Read($"@bits=100 :a!a@a PRIVMSG #c :{typed}").Message;
        Assert.That(message.Support, Is.EqualTo(SupportKind.Bits));
        Assert.That(message.SupportCount, Is.EqualTo(100));
        Assert.That(message.Text, Is.EqualTo(shown));
        Assert.That(Read(Said).Message.Support, Is.EqualTo(SupportKind.None));
    }

    [TestCase("moderator/1,bot-badge/1", true)]
    [TestCase("moderator/1", false)]
    public void Message_KnowsABot(string badges, bool expected)
    {
        Assert.That(Read($"@badges={badges} :a!a@a PRIVMSG #c :hi").Message.IsBot, Is.EqualTo(expected));
    }

    [Test]
    public void Message_KnowsWhomItAnswers()
    {
        ChatMessage answer = Read("@reply-parent-user-login=chan :a!a@a PRIVMSG #chan :@chan hi").Message;
        Assert.That(answer.ReplyTo, Is.EqualTo("chan"));
        Assert.That(Read(Said).Message.ReplyTo, Is.Empty);
    }

    [TestCase("25:9-20")]
    [TestCase("25:x-y")]
    [TestCase("25")]
    [TestCase("25:")]
    [TestCase("")]
    public void EmotePlacesThatMakeNoSense_AreLeftOut(string places)
    {
        Assert.That(Read($"@emotes={places} :a!a@a PRIVMSG #c :hello").Message.Emotes, Is.Empty);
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

    [TestCase("@login=ann;target-msg-id=m1 :tmi.twitch.tv CLEARMSG #chan :hello", ChatEventKind.MessageDeleted, "m1")]
    [TestCase("@ban-duration=1;target-user-id=42 :tmi.twitch.tv CLEARCHAT #chan :ann", ChatEventKind.UserCleared,
        "42")]
    [TestCase("@room-id=7 :tmi.twitch.tv CLEARCHAT #chan", ChatEventKind.ChatCleared, "")]
    [TestCase("@room-id=7;slow=0 :tmi.twitch.tv ROOMSTATE #chan", ChatEventKind.Joined, "7")]
    [TestCase("PING :tmi.twitch.tv", ChatEventKind.Ping, "tmi.twitch.tv")]
    [TestCase(":tmi.twitch.tv RECONNECT", ChatEventKind.Reconnect, "")]
    [TestCase(":tmi.twitch.tv 001 x :Welcome", ChatEventKind.Other, "001")]
    public void Events_SayWhatHappened(string line, ChatEventKind kind, string subject)
    {
        ChatEvent happened = Read(line);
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
