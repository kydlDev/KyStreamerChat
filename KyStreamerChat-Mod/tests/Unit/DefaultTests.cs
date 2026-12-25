// DefaultTests.cs - what nobody filled in is empty, never null and never a leftover.

using System;
using System.Collections.Generic;
using KyStreamerChat.Core;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Features.Twitch.Domain;
using KyStreamerChat.Features.YouTube.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>
///     The small data classes start empty; the names of the log lines and the marker of the lab are fixed.
/// </summary>
[TestFixture]
internal sealed class DefaultTests
{
    [Test]
    public void ANewMessage_IsEmpty()
    {
        ChatMessage message = new();
        Assert.That(message.Id + message.UserId + message.Author + message.Colour + message.Text + message.ReplyTo +
                    message.SupportAmount, Is.Empty);
        Assert.That(new ChatEvent().Subject, Is.Empty);
        Assert.That(new IrcMessage().Command + new IrcMessage().Sender + new IrcMessage().Text, Is.Empty);
    }

    [Test]
    public void ANewEmote_IsEmpty()
    {
        ChatEmote emote = new();
        Assert.That(emote.Id + emote.Name + emote.StillPicture + emote.MovingPicture, Is.Empty);
        EmoteChange change = new();
        Assert.That(change.Source + change.Id + change.NewName, Is.Empty);
        EmoteList list = new();
        Assert.That(list.SetId, Is.Empty);
        Assert.That(list.Emotes, Is.Empty);
    }

    [Test]
    public void ANewAnswer_IsEmpty()
    {
        YouTubeAnswer answer = new();
        Assert.That(answer.Video + answer.ChannelId + answer.Handle + answer.Token + answer.Version, Is.Empty);
    }

    [Test]
    public void TheLab_FindsItsMarker()
    {
        Assert.That(Architecture.Tag, Is.EqualTo($"KyStreamerChat-KYDL-SPEC-V{Architecture.Version}"));
    }

    [Test]
    public void ALogLine_NamesWhereItComesFrom()
    {
        var lines = new List<string>();
        Action<string> usual = RuleLog.Sink;
        RuleLog.Sink = lines.Add;
        RuleLog.ForgetPacing();
        try
        {
            _ = new BoxRect(1f, 2f, 3f, 4f).ToString();
            _ = new LayoutPlan(true, false, false, false).ToString();
        }
        finally
        {
            RuleLog.Sink = usual;
        }

        Assert.That(lines, Has.Some.StartsWith("BoxRect.ToString: returns x=1"));
        Assert.That(lines, Has.Some.StartsWith("LayoutPlan.ToString: returns stream=True"));
    }
}
