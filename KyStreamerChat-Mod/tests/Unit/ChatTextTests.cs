// ChatTextTests.cs - unit tests of the text clean-up and the name colours.

using System;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the text clean-up and the name colours.</summary>
[TestFixture]
public class ChatTextTests
{
    [TestCase("hello", "hello")]
    [TestCase("  two   words \t here ", "two words here")]
    [TestCase("line\nbreak\r\n", "line break")]
    [TestCase("bell\u0007", "bell")]
    [TestCase("hid\u202eden", "hidden")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Clean_GivesOneTidyLine(string text, string expected)
    {
        Assert.That(TextCleaner.Clean(text), Is.EqualTo(expected));
    }

    [Test]
    public void Clean_LeavesNoFormattingAViewerTyped()
    {
        Assert.That(TextCleaner.Clean("<size=500>big"), Is.EqualTo("<noparse><</noparse>size=500>big"));
        Assert.That(TextCleaner.Clean("</noparse><b>"),
            Is.EqualTo("<noparse><</noparse>/noparse><noparse><</noparse>b>"));
    }

    [Test]
    public void Tidy_LeavesTheSmileysReadable()
    {
        Assert.That(TextCleaner.Tidy(" I <3  you "), Is.EqualTo("I <3 you"));
    }

    [Test]
    public void Clean_CutsStackedAccents()
    {
        Assert.That(TextCleaner.Clean("a\u0301\u0302\u0303\u0304b\u0301"), Is.EqualTo("a\u0301\u0302b\u0301"));
        Assert.That(TextCleaner.Clean("a\u20dd\u20dd\u20dd"), Is.EqualTo("a\u20dd\u20dd"));
        Assert.That(TextCleaner.Clean("a\u0301\u0302\u202e\u0303\u200b\u0304"), Is.EqualTo("a\u0301\u0302"));
    }

    [Test]
    public void Clean_KeepsAtMostTheLimit()
    {
        string most = new('x', TextCleaner.MostCharacters);
        Assert.That(TextCleaner.Clean(most), Is.EqualTo(most));
        Assert.That(TextCleaner.Clean(most + "y"), Is.EqualTo(most));
    }

    [Test]
    public void Clean_NeverCutsAnEmojiInTwo()
    {
        string start = new('x', TextCleaner.MostCharacters - 1);
        Assert.That(TextCleaner.Clean(start + "\U0001F600"), Is.EqualTo(start));
        string fits = new string('x', TextCleaner.MostCharacters - 2) + "\U0001F600";
        Assert.That(TextCleaner.Clean(fits), Is.EqualTo(fits));
        Assert.That(TextCleaner.Clean(fits + "z"), Is.EqualTo(fits));
    }

    [Test]
    public void Colour_ThatIsReadable_StaysAsChosen()
    {
        Assert.That(NameColour.Of("#FF7F50", "Ann"), Is.EqualTo("#FF7F50"));
        Assert.That(NameColour.Of("#00ff7f", "Ann"), Is.EqualTo("#00FF7F"));
    }

    [TestCase("#000000")]
    [TestCase("#0000FF")]
    [TestCase("#8B0000")]
    public void Colour_ThatIsTooDark_GetsLighter(string dark)
    {
        string shown = NameColour.Of(dark, "Ann");
        Assert.That(Brightness(shown), Is.GreaterThanOrEqualTo(NameColour.LeastBrightness - 0.01d));
        Assert.That(Brightness(shown), Is.LessThan(0.7d), "only as light as needed");
    }

    [Test]
    public void Colour_KeepsItsTone_WhenItGetsLighter()
    {
        string blue = NameColour.Of("#0000FF", "Ann");
        Assert.That(blue.Substring(5), Is.EqualTo("FF"));
        Assert.That(blue.Substring(1, 2), Is.EqualTo(blue.Substring(3, 2)));
    }

    [TestCase("")]
    [TestCase(null)]
    [TestCase("red")]
    [TestCase("#12345")]
    [TestCase("#GGGGGG")]
    [TestCase("1234567")]
    public void Colour_ThatIsNone_IsAlwaysTheSameForTheName(string none)
    {
        string first = NameColour.Of(none, "Ann");
        Assert.That(first, Does.Match("^#[0-9A-F]{6}$"));
        Assert.That(NameColour.Of(none, "Ann"), Is.EqualTo(first));
        Assert.That(NameColour.Of(none, null), Does.Match("^#[0-9A-F]{6}$"));
    }

    [Test]
    public void Colour_DiffersBetweenNames()
    {
        string[] names = { "Ann", "Bob", "Cleo", "Dan", "Eve", "Finn", "Gus", "Hal" };
        Assert.That(names.Select(n => NameColour.Of("", n)).Distinct().Count(), Is.GreaterThan(2));
    }

    private static double Brightness(string hex)
    {
        double red = Convert.ToInt32(hex.Substring(1, 2), 16) / 255d;
        double green = Convert.ToInt32(hex.Substring(3, 2), 16) / 255d;
        double blue = Convert.ToInt32(hex.Substring(5, 2), 16) / 255d;
        return 0.299d * red + 0.587d * green + 0.114d * blue;
    }
}
