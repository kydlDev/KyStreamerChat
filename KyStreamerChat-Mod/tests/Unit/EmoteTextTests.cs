// EmoteTextTests.cs - unit tests of the room the text leaves for emotes and of the picture sheets.

using System;
using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Gif;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the room the text leaves for emotes and of the picture sheets.</summary>
[TestFixture]
public class EmoteTextTests
{
    private static readonly Dictionary<string, EmotePlace> Known = new()
    {
        { "Kappa", new EmotePlace { Number = 1, Shape = 1f } },
        { "Wide", new EmotePlace { Number = 2, Shape = 3f } },
        { "Hat", new EmotePlace { Number = 3, Shape = 2f, OnTop = true } }
    };

    private static string Room(string link, string each)
    {
        return $"<link=\"{link}\"><color=#00000000><mspace={each}em>000</mspace></color></link>";
    }

    private static string Write(string text, float size = 1.5f)
    {
        return EmoteText.Write(text, size, word => Known.TryGetValue(word, out EmotePlace place) ? place : null);
    }

    private static GifImage Image(int width, int height, params double[] seconds)
    {
        return new GifImage
        {
            Width = width,
            Height = height,
            Frames = seconds.Select((s, i) => new GifFrame
            {
                Seconds = s,
                Pixels = Enumerable.Repeat((byte)(i + 1), width * height * 4).ToArray()
            }).ToList()
        };
    }

    [Test]
    public void WordsWithoutAPicture_StayAsTheyAre()
    {
        Assert.That(Write("hello kappa  there"), Is.EqualTo("hello kappa  there"));
        Assert.That(Write(""), Is.Empty);
    }

    [Test]
    public void AnEmote_GetsRoomAsWideAsItsPicture()
    {
        Assert.That(Write("hi Kappa !"), Is.EqualTo("hi " + Room("1", "0.5") + " !"));
        Assert.That(Write("Wide"), Is.EqualTo(Room("2", "1.5")));
        Assert.That(Write("Kappa", 1f), Is.EqualTo(Room("1", "0.333")));
    }

    [Test]
    public void EmotesNextToEachOther_KeepTheirOwnRoom()
    {
        Assert.That(Write("Kappa Wide Kappa"),
            Is.EqualTo(Room("1", "0.5") + " " + Room("2", "1.5") + " " + Room("1", "0.5")));
    }

    [Test]
    public void AnEmoteOnTop_TakesNoRoomOfItsOwn()
    {
        Assert.That(Write("Kappa Hat Hat x"), Is.EqualTo(Room("1,3,3", "0.5") + " x"));
    }

    [Test]
    public void AnEmoteOnTopOfNothing_IsAnOrdinaryOne()
    {
        Assert.That(Write("Hat"), Is.EqualTo(Room("3", "1")));
        Assert.That(Write("Kappa x Hat"), Is.EqualTo(Room("1", "0.5") + " x " + Room("3", "1")));
    }

    [Test]
    public void AWordThatIsNoEmote_KeepsItsFormattingAsText()
    {
        Assert.That(Write("<b> Kappa"), Is.EqualTo("<noparse><</noparse>b> " + Room("1", "0.5")));
    }

    [Test]
    public void AnIcon_HasItsOwnHeight()
    {
        Assert.That(EmoteText.Icon(new EmotePlace { Number = 7, Height = 0.9f, Shape = 2f }), Is.EqualTo(Room("7",
            "0.6")));
        Assert.That(EmoteText.Icon(null), Is.Empty);
    }

    [TestCase("name", new int[0])]
    [TestCase("1", new[] { 1 })]
    [TestCase("1,3,3", new[] { 1, 3, 3 })]
    [TestCase("https://x", new int[0])]
    [TestCase("1,x", new int[0])]
    [TestCase("-1", new int[0])]
    [TestCase("", new int[0])]
    [TestCase(null, new int[0])]
    public void Numbers_AreReadBack(string link, int[] expected)
    {
        Assert.That(EmoteText.Numbers(link), Is.EqualTo(expected));
    }

    [Test]
    public void Lines_ShowEmotesOnlyInWhatAViewerSaid()
    {
        ChatLog log = new();
        log.Add(new ChatMessage { Platform = ChatPlatform.Game, Text = "Kappa" });
        log.Add(new ChatMessage { Platform = ChatPlatform.Twitch, Author = "Kappa", Colour = "#FFFFFF", Text = "Kapp" +
            "a" });
        Assert.That(ChatLines.Build(log.Messages, true, null, m => Write(m.Text)),
            Is.EqualTo("Kappa\n<link=\"name\"><color=#FFFFFF><b>Kappa</b></color>:</link> " + Room("1", "0.5")));
    }

    [Test]
    public void Sheet_HoldsEveryPicture_TheFirstAtTheTop()
    {
        GifSheet sheet = GifSheet.Of(Image(2, 1, 1d, 1d, 1d));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(new[] { sheet.Columns, sheet.Rows, sheet.Width, sheet.Height, sheet.Count },
                Is.EqualTo(new[] { 2, 2, 4, 2, 3 }));
            Assert.That(sheet.Pixels.Where((_, i) => i % 4 == 0), Is.EqualTo(new byte[] { 3, 3, 0, 0, 1, 1, 2, 2 }));
            Assert.That(new[] { sheet.LeftOf(1), sheet.BottomOf(1), sheet.LeftOf(2), sheet.BottomOf(2) },
                Is.EqualTo(new[] { 2, 1, 0, 0 }));
        }
    }

    [Test]
    public void Sheet_TurnsThePictureUpsideDown_ForUnity()
    {
        GifImage image = Image(1, 2, 1d);
        image.Frames[0].Pixels = new byte[] { 1, 1, 1, 1, 9, 9, 9, 9 };
        Assert.That(GifSheet.Of(image).Pixels, Is.EqualTo(new byte[] { 9, 9, 9, 9, 1, 1, 1, 1 }));
    }

    [TestCase(0d, 0)]
    [TestCase(0.09d, 0)]
    [TestCase(0.1d, 1)]
    [TestCase(0.29d, 1)]
    [TestCase(0.35d, 2)]
    [TestCase(0.45d, 0)]
    [TestCase(40.15d, 1)]
    public void PictureAt_FollowsTheTimes_AndStartsAgain(double seconds, int picture)
    {
        Assert.That(GifSheet.Of(Image(1, 1, 0.1d, 0.2d, 0.1d)).PictureAt(seconds), Is.EqualTo(picture));
    }

    [Test]
    public void Sheet_NeedsAPicture()
    {
        Assert.That(() => GifSheet.Of(null), Throws.ArgumentException);
        Assert.That(() => GifSheet.Of(Image(1, 1)), Throws.ArgumentException);
        Assert.That(GifSheet.Of(Image(1, 1, 0d)).PictureAt(5d), Is.Zero);
    }

    [Test]
    public void Clear_LeavesNoEmote()
    {
        EmoteBook book = new();
        book.Set(EmoteService.Bttv, ChatPlatform.Game, new[] { new ChatEmote { Name = "a", Id = "1" } });
        book.Set(EmoteService.Bttv, ChatPlatform.Twitch, new[] { new ChatEmote { Name = "b", Id = "2" } });
        Assert.That(book.Clear(), Is.EqualTo(2));
        Assert.That(book.Count, Is.Zero);
    }
}
