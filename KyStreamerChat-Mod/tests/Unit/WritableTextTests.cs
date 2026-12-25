// WritableTextTests.cs - characters the font cannot draw are left out, everything else stays as it was.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>A font that knows everything but braille dots: the picture that made the game stand still.</summary>
[TestFixture]
internal sealed class WritableTextTests
{
    private static bool NoDots(string character)
    {
        return character[0] < '\u2800' || character[0] > '\u28FF';
    }

    [TestCase("hello", "hello")]
    [TestCase("", "")]
    [TestCase("\u2804\u28FF\u2819", "")]
    [TestCase("a \u2804\u28FF b", "a b", Description = "no second space")]
    [TestCase("a \u2804 \u28FF b", "a b", Description = "two words of dots")]
    [TestCase("a\u2804b", "ab")]
    [TestCase("a  b", "a  b", Description = "spaces that were there stay")]
    [TestCase("\u00E4\u00F6 \u65E5\u672C \U0001F600", "\u00E4\u00F6 \u65E5\u672C \U0001F600")]
    [TestCase("<b>x\u2804</b>\ny", "<b>x</b>\ny", Description = "formatting and lines stay")]
    public void Keep_LeavesOutOnlyWhatTheFontCannotDraw(string text, string expected)
    {
        Assert.That(new WritableText(NoDots).Keep(text), Is.EqualTo(expected));
    }

    [Test]
    public void Keep_HalfOfAnEmoji_IsLeftOut()
    {
        Assert.That(new WritableText(_ => true).Keep("a\uD83Db\uDE00"), Is.EqualTo("ab"));
    }

    [Test]
    public void Keep_AsksOnceForACharacterAndNeverForPlainLetters()
    {
        var asked = new List<string>();
        var writable = new WritableText(c =>
        {
            asked.Add(c);
            return NoDots(c);
        });

        writable.Keep(string.Concat(Enumerable.Repeat("ab \u2804\U0001F600", 200)));
        writable.Keep("\u2804 and \U0001F600");

        Assert.That(asked, Is.EqualTo(new[] { "\u2804", "\U0001F600" }));
    }
}
