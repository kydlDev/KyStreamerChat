// GifReaderTests.cs - unit tests of the GIF reader with small hand-made GIFs.

using System;
using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Gif;
using KyStreamerChat.Tests.Common;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the GIF reader with small hand-made GIFs: colours 0 black, 1 red, 2 green, 3 blue.</summary>
[TestFixture]
public class GifReaderTests
{
    private const int Many = 100;

    private static byte[] Header(int width, int height)
    {
        return new byte[]
        {
            (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a', (byte)width, (byte)(width >> 8),
            (byte)height, (byte)(height >> 8), 0x81, 0, 0, 0, 0, 0, 255, 0, 0, 0, 255, 0, 0, 0, 255
        };
    }

    private static byte[] Control(int disposal, int delay, int seeThrough = -1)
    {
        return new byte[]
        {
            0x21, 0xF9, 4, (byte)((disposal << 2) | (seeThrough >= 0 ? 1 : 0)), (byte)delay, (byte)(delay >> 8),
            (byte)Math.Max(0, seeThrough), 0
        };
    }

    // every pixel as its own code, with a clear code before each pair, so the code size never grows
    private static byte[] Picture(int left, int top, int width, int height, string pixels, bool interlaced = false)
    {
        List<int> codes = new();
        for (int i = 0; i < pixels.Length; i++)
        {
            if (i % 2 == 0)
            {
                codes.Add(4);
            }

            codes.Add(pixels[i] - '0');
        }

        codes.Add(5);
        return Picture(left, top, width, height, Pack(codes, 3), interlaced);
    }

    private static byte[] Picture(int left, int top, int width, int height, byte[] packed, bool interlaced = false)
    {
        IEnumerable<byte> head = new byte[]
        {
            0x2C, (byte)left, 0, (byte)top, 0, (byte)width, 0, (byte)height, 0, (byte)(interlaced ? 0x40 : 0), 2,
            (byte)packed.Length
        };
        return head.Concat(packed).Concat(new byte[] { 0 }).ToArray();
    }

    private static byte[] Pack(IEnumerable<int> codes, int bits)
    {
        List<byte> bytes = new();
        int held = 0, count = 0;
        foreach (int code in codes)
        {
            held |= code << count;
            for (count += bits; count >= 8; count -= 8)
            {
                bytes.Add((byte)held);
                held >>= 8;
            }
        }

        bytes.Add((byte)held);
        return bytes.ToArray();
    }

    private static byte[] File(params byte[][] parts)
    {
        return parts.SelectMany(p => p).Concat(new byte[] { 0x3B }).ToArray();
    }

    // the picture as text again: 0 to 3 for the colours, a dot for a see-through pixel
    private static string Shown(GifFrame frame)
    {
        return string.Concat(Enumerable.Range(0, frame.Pixels.Length / 4).Select(i =>
        {
            byte[] p = frame.Pixels.Skip(i * 4).Take(4).ToArray();
            int colour = p[3] == 0 ? 4 : Array.IndexOf(p, (byte)255, 0, 3) + 1;
            return "0123."[colour].ToString();
        }));
    }

    [Test]
    public void AWholeMovingFile_IsRead()
    {
        GifImage gif = GifReader.Read(GifPacker.Moving(40, 5), Many);
        Assert.That(gif.Frames.Select(f => f.Pixels[0]), Is.EqualTo(new[] { 0, 3, 6, 9, 12 }));
        Assert.That(gif.Frames.Sum(f => f.Seconds), Is.EqualTo(0.2d).Within(0.0001d));
    }

    [Test]
    public void OnePicture_KeepsItsPixels()
    {
        GifImage gif = GifReader.Read(File(Header(3, 2), Picture(0, 0, 3, 2, "123012")), Many);
        Assert.That(new[] { gif.Width, gif.Height, gif.Frames.Count }, Is.EqualTo(new[] { 3, 2, 1 }));
        Assert.That(Shown(gif.Frames[0]), Is.EqualTo("123012"));
    }

    [Test]
    public void PackedRuns_AreUnpacked()
    {
        // 1, then "11" (the code that is only being made), then "111", end: six times red
        byte[] packed = Pack(new[] { 4, 1, 6, 7 }, 3);
        GifImage gif = GifReader.Read(File(Header(6, 1), Picture(0, 0, 6, 1, packed)), Many);
        Assert.That(Shown(gif.Frames[0]), Is.EqualTo("111111"));
    }

    [Test]
    public void SeeThroughPixels_ShowThePictureBefore()
    {
        GifImage gif = GifReader.Read(File(Header(2, 2), Control(1, 5), Picture(0, 0, 2, 2, "1111"),
            Control(1, 5, 0), Picture(0, 0, 2, 2, "0230")), Many);
        Assert.That(gif.Frames.Select(Shown), Is.EqualTo(new[] { "1111", "1231" }));
    }

    [Test]
    public void ClearAfter_LeavesAHole_AndRestoreAfter_LeavesNothing()
    {
        GifImage gif = GifReader.Read(File(Header(2, 2), Picture(0, 0, 2, 2, "1111"),
            Control(3, 5), Picture(0, 0, 1, 1, "2"),
            Control(2, 5), Picture(1, 1, 1, 1, "3"),
            Control(0, 5), Picture(0, 0, 1, 1, "3")), Many);
        Assert.That(gif.Frames.Select(Shown), Is.EqualTo(new[] { "1111", "2111", "1113", "311." }));
    }

    [Test]
    public void InterlacedRows_AreSorted()
    {
        GifImage gif = GifReader.Read(File(Header(1, 8), Picture(0, 0, 1, 8, "01223333", true)), Many);
        Assert.That(Shown(gif.Frames[0]), Is.EqualTo("03231323"));
    }

    [TestCase(0, GifReader.UsualSeconds)]
    [TestCase(1, GifReader.UsualSeconds)]
    [TestCase(2, 0.02d)]
    [TestCase(300, 3d)]
    public void Delay_IsReadLikeABrowserDoes(int hundredths, double seconds)
    {
        GifImage gif = GifReader.Read(File(Header(1, 1), Control(0, hundredths), Picture(0, 0, 1, 1, "1")), Many);
        Assert.That(gif.Frames[0].Seconds, Is.EqualTo(seconds).Within(0.0001d));
    }

    [Test]
    public void TooManyPictures_AreThinnedOut_AndTheLengthStays()
    {
        byte[][] pictures = Enumerable.Range(0, 11)
            .SelectMany(i => new[] { Control(0, 10), Picture(0, 0, 1, 1, (i % 4).ToString()) }).ToArray();
        GifImage gif = GifReader.Read(File(new[] { Header(1, 1) }.Concat(pictures).ToArray()), 4);
        Assert.That(gif.Frames, Has.Count.EqualTo(3)); // pictures 0, 4 and 8
        Assert.That(gif.Frames.Select(Shown), Is.EqualTo(new[] { "0", "0", "0" }));
        Assert.That(gif.Frames.Sum(f => f.Seconds), Is.EqualTo(1.1d).Within(0.0001d));
    }

    [Test]
    public void AFileThatBreaksOff_GivesThePicturesBefore()
    {
        byte[] whole = File(Header(1, 1), Picture(0, 0, 1, 1, "1"), Picture(0, 0, 1, 1, "2"));
        GifImage gif = GifReader.Read(whole.Take(whole.Length - 4).ToArray(), Many);
        Assert.That(gif.Frames.Select(Shown), Is.EqualTo(new[] { "1" }));
    }

    [Test]
    public void OtherExtensions_AreSkipped()
    {
        byte[] comment = { 0x21, 0xFE, 2, (byte)'h', (byte)'i', 1, (byte)'!', 0 };
        Assert.That(GifReader.Read(File(Header(1, 1), comment, Picture(0, 0, 1, 1, "3")), Many).Frames,
            Has.Count.EqualTo(1));
    }

    // a picture of one pixel with two colours of its own: black and blue
    private static byte[] OwnColours(int pixel)
    {
        byte[] head = { 0x2C, 0, 0, 0, 0, 1, 0, 1, 0, 0x80, 0, 0, 0, 0, 0, 255, 2, 2 };
        return head.Concat(Pack(new[] { 4, pixel, 5 }, 3)).Concat(new byte[] { 0 }).ToArray();
    }

    [TestCase(1, "3", Description = "not the red of the file")]
    [TestCase(2, ".", Description = "a colour it does not have")]
    public void ColoursOfThePicture_BeatTheOnesOfTheFile(int pixel, string shown)
    {
        Assert.That(Shown(GifReader.Read(File(Header(1, 1), OwnColours(pixel)), Many).Frames[0]), Is.EqualTo(shown));
    }

    [Test]
    public void RowsThatAreNotInterlaced_StayAsTheyAre()
    {
        Assert.That(Shown(GifReader.Read(File(Header(1, 3), Picture(0, 0, 1, 3, "123")), Many).Frames[0]),
            Is.EqualTo("123"));
    }

    [Test]
    public void TheSeeThroughColour_CountsForOnePictureOnly()
    {
        GifImage gif = GifReader.Read(File(Header(1, 1), Control(0, 5, 1), Picture(0, 0, 1, 1, "2"),
            Picture(0, 0, 1, 1, "1")), Many);
        Assert.That(gif.Frames.Select(Shown), Is.EqualTo(new[] { "2", "1" }));
    }

    [Test]
    public void OnlyAWholeControlBlock_SetsTheTime()
    {
        byte[] cut = { 0x21, 0xF9, 2, 4, 50, 0 };
        byte[] comment = { 0x21, 0xFE, 4, 0, 50, 0, 0, 0 };
        GifImage gif = GifReader.Read(File(Header(1, 1), cut, comment, Picture(0, 0, 1, 1, "1")), Many);
        Assert.That(gif.Frames[0].Seconds, Is.EqualTo(GifReader.UsualSeconds));
    }

    [TestCase(GifReader.MostSide, 1)]
    [TestCase(1, GifReader.MostSide)]
    public void TheBiggestSize_IsRead(int width, int height)
    {
        Assert.That(GifReader.Read(File(Header(width, height), Picture(0, 0, 1, 1, "1")), Many).Width,
            Is.EqualTo(width));
    }

    [Test]
    public void WhatIsWrong_IsNamed()
    {
        (byte[] File, string Problem)[] broken =
        {
            (new byte[40], "this is not a GIF"), (File(Header(1, 1)), "broken GIF: no picture in it"),
            (File(Header(0, 1)), "broken GIF: 0 x 1"), (File(Header(1, 0)), "broken GIF: 1 x 0"),
            (File(Header(513, 1)), "broken GIF: 513 x 1"), (File(Header(1, 513)), "broken GIF: 1 x 513"),
            (File(Header(1, 1), new byte[] { 0x99 }), "broken GIF: block 153"),
            (File(Header(1, 1), Picture(1, 0, 1, 1, "1")), "broken GIF: picture 1 x 1 at 1, 0"),
            (File(Header(1, 1), Picture(0, 1, 1, 1, "1")), "broken GIF: picture 1 x 1 at 0, 1")
        };
        foreach ((byte[] file, string problem) in broken)
        {
            Assert.That(() => GifReader.Read(file, Many),
                Throws.InstanceOf<FormatException>().With.Message.EqualTo(problem));
        }
    }

    [Test]
    public void WhatIsNoGif_IsAFormatException()
    {
        byte[][] broken =
        {
            null, Array.Empty<byte>(), new byte[40], Header(1, 1), File(Header(1, 1)), File(Header(0, 1)),
            File(Header(GifReader.MostSide + 1, 1)), File(Header(1, 1), Picture(1, 0, 1, 1, "1")),
            File(Header(1, 1), new byte[] { 0x99 })
        };
        foreach (byte[] file in broken)
        {
            Assert.That(() => GifReader.Read(file, Many), Throws.InstanceOf<FormatException>());
        }
    }
}
