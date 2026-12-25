// ChatPropertyTests.cs - property tests (FsCheck): what must hold for anything a viewer or a service sends.

using System;
using FsCheck;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Kick.Domain;
using KyStreamerChat.Features.Twitch.Domain;
using KyStreamerChat.Tests.Common;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Property tests (FsCheck): what must hold for anything a viewer or a service sends.</summary>
[TestFixture]
public class ChatPropertyTests
{
    private const string PlainBracket = "<noparse><</noparse>";
    private static readonly Gen<string> Typed = Props.TextFrom("ab <>/=\"b\n\t\u0301\u202e\U0001F600@#", 700);

    [Test]
    public void ACleanText_IsOneLineWithoutFormatting()
    {
        Props.Check(Prop.ForAll(Typed.ToArbitrary(), text =>
        {
            string clean = TextCleaner.Clean(text);
            return !clean.Replace(PlainBracket, "").Contains("<") && !clean.Contains("\n") && !clean.Contains("  ") &&
                   clean.Replace(PlainBracket, "<").Length <= TextCleaner.MostCharacters;
        }));
    }

    [Test]
    public void TidyingTwice_ChangesNothingMore()
    {
        Props.Check(Prop.ForAll(Typed.ToArbitrary(), text =>
        {
            string once = TextCleaner.Tidy(text);
            return TextCleaner.Tidy(once) == once;
        }));
    }

    [Test]
    public void ANameColour_IsAlwaysReadable()
    {
        Props.Check(Prop.ForAll(Gen.Choose(0, 0xFFFFFF).ToArbitrary(), chosen =>
        {
            int shown = Convert.ToInt32(NameColour.Of($"#{chosen:X6}", "Ann").Substring(1), 16);
            double bright = 0.299d * (shown >> 16) + 0.587d * ((shown >> 8) & 255) + 0.114d * (shown & 255);
            return bright / 255d >= NameColour.LeastBrightness - 0.01d;
        }));
    }

    [Test]
    public void TheBox_NeverLeavesTheScreen()
    {
        Gen<BoxWishes> wishes = from width in Gen.Choose(30, 400)
                                from height in Gen.Choose(30, 400)
                                from right in Gen.Choose(-1920, 1920)
                                from up in Gen.Choose(-1080, 1080)
                                select new BoxWishes
                                {
                                    WidthPercent = width,
                                    HeightPercent = height,
                                    MoveRight = right,
                                    MoveUp = up
                                };
        Gen<BoxRect> screens = from width in Gen.Choose(640, 5120)
                               from height in Gen.Choose(480, 2160)
                               select new BoxRect(0f, 0f, width, height);
        Props.Check(Prop.ForAll(wishes.ToArbitrary(), screens.ToArbitrary(), (wish, screen) =>
        {
            BoxRect box = BoxRules.Place(new BoxRect(100f, 50f, 400f, 200f), screen, wish.MoveUp > 0, wish);
            return box.X >= 0f && box.Y >= 0f && box.X + box.Width <= screen.Width + 0.01f &&
                   box.Y + box.Height <= screen.Height + 0.01f;
        }));
    }

    [Test]
    public void ATagOfTheChannel_IsFoundAnywhereInAMessage()
    {
        Gen<string> names = Props.TextFrom("abcXYZ019_", 25);
        Gen<string> words = Props.TextFrom("abc !?.,", 30);
        Props.Check(Prop.ForAll(names.ToArbitrary(), words.ToArbitrary(), words.ToArbitrary(), (name, before, after) =>
            Mentions.IsForStreamer(new ChatMessage { Text = $"{before}@{name} {after}" }, name.ToUpperInvariant())));
    }

    [Test]
    public void ALineOfTwitch_IsAlwaysReadWithoutAnError()
    {
        Gen<string> lines = Props.TextFrom("@=;: /-,019ab!#", 80);
        Props.Check(Prop.ForAll(lines.ToArbitrary(), line =>
            TwitchEvents.From(IrcParser.Parse($"@emotes={line.Replace(' ', '_')} :a!a@a PRIVMSG #c " +
                                              $":{line}")).Message != null &&
            TwitchEvents.From(IrcParser.Parse(line)) != null));
    }

    [Test]
    public void BrokenJson_IsAlwaysAFormatException()
    {
        Gen<string> texts = Props.TextFrom("{}[]\":,\\u019-+.eEtruefalsn ", 40);
        Props.Check(Prop.ForAll(texts.ToArbitrary(), text =>
        {
            bool understood = true;
            try
            {
                JsonReader.Read(text);
            }
            catch (Exception ex)
            {
                understood = ex is FormatException;
            }

            return understood;
        }), 2000);
    }

    [Test]
    public void AKickName_StaysTheSame_WhenItIsTypedAgain()
    {
        Gen<string> typed = Props.TextFrom("abcXYZ019_-@/.: ", 30);
        Props.Check(Prop.ForAll(typed.ToArbitrary(), text =>
        {
            string name = KickChannel.Name(text);
            return KickChannel.Name(name) == name;
        }));
    }
}
