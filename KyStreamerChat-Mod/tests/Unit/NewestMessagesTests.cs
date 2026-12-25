// NewestMessagesTests.cs - only the messages that can be seen are written, and pins still know what left the box.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Only the newest messages are written; what is left out counts as gone from the box.</summary>
[TestFixture]
internal sealed class NewestMessagesTests
{
    // a gift, a line of the game, then four messages
    private static ChatLog Log()
    {
        ChatLog log = new();
        log.Add(new ChatMessage { Platform = ChatPlatform.Kick, Id = "gift", Support = SupportKind.Gifted, At = 1d });
        log.Add(new ChatMessage { Platform = ChatPlatform.Game, Id = "game" });
        for (int i = 0; i < 4; i++)
        {
            log.Add(new ChatMessage { Platform = ChatPlatform.Twitch, Id = i.ToString(), At = 1d });
        }

        return log;
    }

    [TestCase(false, 2, "2,3")]
    [TestCase(false, 5, "gift,0,1,2,3")]
    [TestCase(true, 5, "game,0,1,2,3")]
    [TestCase(true, 50, "gift,game,0,1,2,3")]
    [TestCase(true, 0, "")]
    public void Take_GivesTheNewest_OldestFirst(bool withGameLines, int most, string expected)
    {
        IEnumerable<string> ids = NewestMessages.Take(Log().Messages, withGameLines, most).Select(m => m.Id);
        Assert.That(string.Join(",", ids), Is.EqualTo(expected));
    }

    [TestCase(false, 2, 3)]
    [TestCase(true, 5, 1)]
    [TestCase(true, 50, 0)]
    public void LeftOut_CountsOnlyTheStreams(bool withGameLines, int most, int expected)
    {
        ChatLog log = Log();
        Assert.That(NewestMessages.LeftOut(log.Messages, NewestMessages.Take(log.Messages, withGameLines, most)),
            Is.EqualTo(expected));
    }

    [TestCase(2, 1)]
    [TestCase(5, 0)]
    public void AGift_ThatIsNotWrittenAnyMore_IsPinned(int most, int pins)
    {
        ChatLog log = Log();
        int hidden = NewestMessages.LeftOut(log.Messages, NewestMessages.Take(log.Messages, false, most));
        Assert.That(PinRules.Choose(log, false, hidden, 2d, 30d), Has.Count.EqualTo(pins));
    }
}
