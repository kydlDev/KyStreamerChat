// KickTests.cs - unit tests of the Kick channel name, addresses and messages.

using System;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Kick.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the Kick channel name, addresses and messages.</summary>
[TestFixture]
internal class KickTests
{
    private static ChatEvent Read(string name, string data)
    {
        string line = $@"{{""event"":""{name}"",""data"":""{data.Replace("\"", "\\\"")}"",""channel"":""chatrooms.1.v" +
            $@"2""}}";
        return KickEvents.From(JsonReader.Read(line));
    }

    [TestCase("MyChannel", "mychannel")]
    [TestCase(" https://kick.com/My_Channel?x=1", "my-channel")]
    [TestCase("@name", "name")]
    [TestCase("two words", "")]
    [TestCase("a/../b", "a")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Name_IsFoundInWhatThePlayerTyped(string typed, string expected)
    {
        Assert.That(KickChannel.Name(typed), Is.EqualTo(expected));
    }

    [Test]
    public void Name_HasALimit()
    {
        Assert.That(KickChannel.Name(new string('a', KickChannel.MostCharacters)), Has.Length.EqualTo(
            KickChannel.MostCharacters));
        Assert.That(KickChannel.Name(new string('a', KickChannel.MostCharacters + 1)), Is.Empty);
    }

    [Test]
    public void LineAddress_IsBuiltFromWhatKickTells()
    {
        const string answer = @"{""data"":{""connections"":[{""provider"":""other""},
            {""provider"":""pusher"",""credentials"":{""app_key"":""abc123"",""cluster"":""eu2""}}]}}";
        Assert.That(KickChannel.LineAddress(JsonReader.Read(answer)),
            Is.EqualTo("wss://ws-eu2.pusher.com/app/abc123?protocol=7&client=js&version=8.4.0&flash=false"));
    }

    [TestCase(@"{}")]
    [TestCase(@"{""data"":{""connections"":[{""provider"":""other""}]}}")]
    [TestCase(@"{""data"":{""connections"":[{""provider"":""pusher"",""credentials"":{""app_key"":""a"",""cluste" +
        @"r"":""evil.com/""}}]}}")]
    [TestCase(@"{""data"":{""connections"":[{""provider"":""pusher"",""credentials"":{""app_key"":"""",""cluste" +
        @"r"":""eu""}}]}}")]
    public void LineAddress_IsEmpty_WhenTheAnswerIsNoGood(string answer)
    {
        Assert.That(KickChannel.LineAddress(JsonReader.Read(answer)), Is.Empty);
    }

    [Test]
    public void WhatIsSent_IsReadableJson()
    {
        Guid visitor = Guid.NewGuid();
        JsonValue question = JsonReader.Read(KickChannel.ConnectionQuestion(visitor));
        Assert.That(question["client"]["id"].Text, Is.EqualTo(visitor.ToString()));
        Assert.That(question["capabilities"]["accepted_providers"].Items[0]["provider"].Text, Is.EqualTo("pusher"));
        Assert.That(JsonReader.Read(KickChannel.Subscribe("12"))["data"]["channel"].Text, Is.EqualTo("chatrooms.12.v" +
            "2"));
        Assert.That(JsonReader.Read(KickEvents.Pong)["event"].Text, Is.EqualTo("pusher:pong"));
        Assert.That(KickChannel.InfoAddress("a-b"), Is.EqualTo("https://kick.com/api/v2/channels/a-b"));
    }

    [TestCase("subscriber", true)]
    [TestCase("founder", true)]
    [TestCase("sub_gifter", false)]
    [TestCase("verified", false)]
    public void AMessage_KnowsASubscriber(string badge, bool expected)
    {
        ChatEvent said = Read(@"App\\Events\\ChatMessageEvent",
            $@"{{""id"":""m"",""content"":""hi"",""sender"":{{""identity"":{{""badges"":[{{""type"":""{badge}""}}]" +
                $@"}}}}}}");
        Assert.That(said.Message.IsSubscriber, Is.EqualTo(expected));
    }

    [Test]
    public void AMessage_KnowsWhomItAnswers()
    {
        ChatEvent said = Read(@"App\\Events\\ChatMessageEvent",
            @"{""id"":""m"",""content"":""hi"",""type"":""reply"",""metadata"":{""original_sender"":{""username"":""M" +
                @"e""}}}");
        Assert.That(said.Message.ReplyTo, Is.EqualTo("Me"));
    }

    [Test]
    public void AMessage_CarriesEverythingTheBoxNeeds()
    {
        ChatEvent said = Read(@"App\\Events\\ChatMessageEvent",
            @"{""id"":""m1"",""content"":""hi[emote:37226:KEKW][emote:1:Two] " +
                @"<3"",""sender"":{""id"":42,""username"":""Ann"",""identity"":{""color"":""#FF0000"",""badges"":[" +
                    @"{""type"":""moderator""}]}}}");
        ChatMessage message = said.Message;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(said.Kind, Is.EqualTo(ChatEventKind.Message));
            Assert.That(new[] { message.Id, message.UserId, message.Author, message.Colour },
                Is.EqualTo(new[] { "m1", "42", "Ann", "#FF0000" }));
            Assert.That(TextCleaner.Tidy(message.Text), Is.EqualTo("hi KEKW Two <3"));
            Assert.That(message.Emotes["KEKW"], Is.EqualTo("https://files.kick.com/emotes/37226/fullsize"));
            Assert.That(message.Emotes, Has.Count.EqualTo(2));
            Assert.That(message.IsModerator, Is.True);
            Assert.That(message.Platform, Is.EqualTo(ChatPlatform.Kick));
        }
    }

    [TestCase(@"App\\Events\\MessageDeletedEvent", @"{""id"":""x"",""message"":{""id"":""m1""}" +
        @"}", ChatEventKind.MessageDeleted, "m1")]
    [TestCase(@"App\\Events\\UserBannedEvent", @"{""user"":{""id"":42}}", ChatEventKind.UserCleared, "42")]
    [TestCase(@"App\\Events\\ChatroomClearEvent", "{}", ChatEventKind.ChatCleared, "")]
    [TestCase("pusher:ping", "{}", ChatEventKind.Ping, "")]
    [TestCase("pusher_internal:subscription_succeeded", "{}", ChatEventKind.Joined, "chatrooms.1.v2")]
    [TestCase("pusher:error", "code 4001", ChatEventKind.Reconnect, "code 4001")]
    [TestCase(@"App\\Events\\PollUpdateEvent", "{}", ChatEventKind.Other, @"App\Events\PollUpdateEvent")]
    public void Events_SayWhatHappened(string name, string data, ChatEventKind kind, string subject)
    {
        ChatEvent happened = Read(name, data);
        Assert.That(happened.Kind, Is.EqualTo(kind));
        Assert.That(happened.Subject, Is.EqualTo(subject));
    }
}
