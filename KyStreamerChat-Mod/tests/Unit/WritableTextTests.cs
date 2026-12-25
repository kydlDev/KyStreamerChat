// WritableTextTests.cs - characters the font cannot draw are left out, everything else stays as it was.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;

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

    // from the first to the last of each group, and the neighbours that are real characters
    [TestCase("\u00AC\u00AD\u00AE", "\u00AC\u00AE")]
    [TestCase("100 \u034F", "100 ", Description = "BTTV, for a message that is sent twice")]
    [TestCase("100 \U000E0000", "100 ", Description = "7TV and Chatterino")]
    [TestCase("\u034E\u034F\u0350", "\u034E\u0350")]
    [TestCase("\u061B\u061C\u061D", "\u061B\u061D")]
    [TestCase("\u115E\u115F\u1160\u1161", "\u115E\u1161")]
    [TestCase("\u17B3\u17B4\u17B5\u17B6", "\u17B3\u17B6")]
    [TestCase("\u180A\u180B\u180F\u1810", "\u180A\u1810")]
    [TestCase("\u200A\u200B\u200F\u2010", "\u200A\u2010")]
    [TestCase("\u2029\u202A\u202E\u202F", "\u2029\u202F")]
    [TestCase("\u205F\u2060\u206F\u2070", "\u205F\u2070")]
    [TestCase("\u3163\u3164\u3165", "\u3163\u3165")]
    [TestCase("\uFDFF\uFE00\uFE0F\uFE10", "\uFDFF\uFE10")]
    [TestCase("\uFEFE\uFEFF\uFF00", "\uFEFE\uFF00")]
    [TestCase("\uFF9F\uFFA0\uFFA1", "\uFF9F\uFFA1")]
    [TestCase("\uFFEF\uFFF0\uFFF8\uFFF9", "\uFFEF\uFFF9")]
    [TestCase("\U0001BC9F\U0001BCA0\U0001BCA3\U0001BCA4", "\U0001BC9F\U0001BCA4")]
    [TestCase("\U0001D172\U0001D173\U0001D17A\U0001D17B", "\U0001D172\U0001D17B")]
    [TestCase("\U000DFFFF\U000E0000\U000E0FFF\U000E1000", "\U000DFFFF\U000E1000")]
    public void Keep_LeavesOutWhatNobodyIsMeantToSee(string text, string expected)
    {
        Assert.That(new WritableText(_ => true).Keep(text), Is.EqualTo(expected));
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
