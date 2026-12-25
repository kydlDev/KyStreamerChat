// EmojiTests.cs - which characters of a text are emoji, and which picture belongs to each.

using System;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Emoji typed on Twitch and Kick are the same pictures YouTube sends.</summary>
[TestFixture]
internal sealed class EmojiTests
{
    private const string Laugh = "\U0001F923";
    private const string Family = "\U0001F468\u200D\U0001F469\u200D\U0001F467";

    [TestCase(Laugh, "1f923")]
    [TestCase("\U0001F91E\U0001F3FD", "1f91e_1f3fd", Description = "with the colour of the skin")]
    [TestCase(Family, "1f468_200d_1f469_200d_1f467")]
    [TestCase("\U0001F1F7\U0001F1F4", "1f1f7_1f1f4", Description = "a flag is two letters")]
    [TestCase("\U0001F3F4\U000E0067\U000E0062\U000E007F", "1f3f4_e0067_e0062_e007f")]
    [TestCase("\u2764\uFE0F", "2764")]
    [TestCase("\u2764", "2764")]
    [TestCase("\u2B50", "2b50")]
    [TestCase("1\uFE0F\u20E3", "0031_20e3")]
    [TestCase("#\u20E3", "0023_20e3")]
    [TestCase("\u00A9\uFE0F", "00a9", Description = "asked for as a picture")]
    [TestCase("\U0001F3F3\uFE0F\u200D\U0001F308", "1f3f3_200d_1f308")]
    public void Address_IsThePictureYouTubeUses(string emoji, string name)
    {
        Assert.That(Emoji.Address(emoji), Is.EqualTo($"https://fonts.gstatic.com/s/e/notoemoji/16.0/{name}/72.png"));
    }

    [TestCase("")]
    [TestCase("lol")]
    [TestCase("1")]
    [TestCase("12\u20E3")]
    [TestCase("\u00A9", Description = "a plain copyright sign is text")]
    [TestCase("\U0001F1F7", Description = "half a flag")]
    [TestCase("\uD83E", Description = "half a character")]
    [TestCase(Laugh + Laugh, Description = "two of them")]
    [TestCase("\u65E5\u672C")]
    [TestCase("\u2804")]
    public void Address_IsEmpty_WhenItIsNotOneEmoji(string word)
    {
        Assert.That(Emoji.Address(word), Is.Empty);
    }

    [TestCase(Laugh + Laugh, 0, 2)]
    [TestCase("a" + Laugh, 0, 0)]
    [TestCase("a" + Laugh, 1, 2)]
    [TestCase(Laugh + "\u200D", 0, 2, Description = "nothing is joined to it")]
    [TestCase(Laugh + "\u200Da", 0, 2)]
    public void LengthAt_StopsWhereTheEmojiEnds(string text, int at, int expected)
    {
        Assert.That(Emoji.LengthAt(text, at), Is.EqualTo(expected));
    }

    [Test]
    public void Write_FindsEmoji_InTheMiddleOfAWord()
    {
        string written = EmoteText.Write($"<b>lol{Laugh}{Laugh}!", 1f, Find);
        string room = EmoteText.Write(Laugh, 1f, Find);
        Assert.That(written, Is.EqualTo(TextCleaner.Escape("<b>lol") + room + room + "!"));
        Assert.That(EmoteText.Numbers("23"), Is.EqualTo(new[] { 23 }));
        Assert.That(room, Does.Contain("link=\"23\""));
    }

    [Test]
    public void Write_LeavesAnEmojiWithoutAPicture_AsItIs()
    {
        Assert.That(EmoteText.Write("lol" + Laugh, 1f, _ => null), Is.EqualTo("lol" + Laugh));
    }

    [Test]
    public void TheCleaner_KeepsAFamilyTogether_AndNothingElseUnseen()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TextCleaner.Tidy(Family), Is.EqualTo(Family));
            Assert.That(TextCleaner.Tidy("\u2764\uFE0F\u200D\U0001F525"), Is.EqualTo("\u2764\uFE0F\u200D\U0001F525"));
            Assert.That(TextCleaner.Tidy("a\u200Db"), Is.EqualTo("ab"));
            Assert.That(TextCleaner.Tidy(Laugh + "\u200D"), Is.EqualTo(Laugh));
            Assert.That(TextCleaner.Tidy("\u200D" + Laugh), Is.EqualTo(Laugh));
            Assert.That(TextCleaner.Tidy(Laugh + "\u200Da"), Is.EqualTo(Laugh + "a"));
            Assert.That(TextCleaner.Tidy(Laugh + "\u200B" + Laugh), Is.EqualTo(Laugh + Laugh));
        }
    }

    private static EmotePlace Find(string word)
    {
        return word.Equals(Laugh, StringComparison.Ordinal) ? new EmotePlace { Number = 23, Shape = 1f } : null;
    }
}
