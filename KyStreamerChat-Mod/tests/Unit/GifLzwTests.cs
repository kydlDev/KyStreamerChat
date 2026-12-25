// GifLzwTests.cs - what a real packer writes comes out again, pixel by pixel; broken data gives what there is.

using System;
using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Gif;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the unpacker against a packer that lets the codes grow to 12 bits.</summary>
[TestFixture]
internal sealed class GifLzwTests
{
    // the usual packer: it never clears a full table, it only stops to add to it
    private static byte[] Pack(IReadOnlyList<byte> pixels, int size)
    {
        int clear = 1 << size, next = clear + 2, bits = size + 1, held = 0, count = 0;
        var known = new Dictionary<(int, byte), int>();
        var bytes = new List<byte>();

        void Write(int code)
        {
            held |= code << count;
            for (count += bits; count >= 8; count -= 8)
            {
                bytes.Add((byte)held);
                held >>= 8;
            }
        }

        Write(clear);
        int run = pixels[0];
        foreach (byte pixel in pixels.Skip(1))
        {
            if (known.TryGetValue((run, pixel), out int longer))
            {
                run = longer;
                continue;
            }

            Write(run);
            if (next < 4096)
            {
                bits += next == 1 << bits ? 1 : 0;
                known[(run, pixel)] = next++;
            }

            run = pixel;
        }

        Write(run);
        bits += next == 1 << bits && bits < 12 ? 1 : 0;
        Write(clear + 1);
        bytes.Add((byte)held);
        return bytes.ToArray();
    }

    [TestCase(1, 3000)]
    [TestCase(2, 20000)]
    [TestCase(4, 9000)]
    [TestCase(8, 7000, Description = "more runs than there are codes")]
    public void WhatWasPacked_ComesOutAgain(int size, int count)
    {
        var random = new Random(size);
        byte[] pixels = Enumerable.Range(0, count).Select(_ => (byte)random.Next(1 << size)).ToArray();
        var unpacker = new GifLzw();
        Assert.That(unpacker.Unpack(Pack(pixels, size), size, count), Is.EqualTo(pixels));
        Assert.That(unpacker.Unpack(Pack(pixels, size), size, count), Is.EqualTo(pixels), "the tables are used again");
    }

    [Test]
    public void OneColour_IsOneLongRun()
    {
        byte[] pixels = Enumerable.Repeat((byte)3, 5000).ToArray();
        Assert.That(new GifLzw().Unpack(Pack(pixels, 2), 2, pixels.Length), Is.EqualTo(pixels));
    }

    [TestCase(new byte[] { 204 }, new byte[] { 1, 0, 0, 0 }, Description = "two bits are left, a code has three")]
    [TestCase(new byte[] { 52 }, new byte[] { 0, 0, 0, 0 }, Description = "a run before the first pixel")]
    [TestCase(new byte[0], new byte[] { 0, 0, 0, 0 })]
    public void BrokenData_GivesWhatThereIs(byte[] packed, byte[] expected)
    {
        Assert.That(new GifLzw().Unpack(packed, 2, 4), Is.EqualTo(expected));
    }

    [TestCase(0)]
    [TestCase(9)]
    public void AnImpossibleCodeSize_IsNamed(int size)
    {
        Assert.That(() => new GifLzw().Unpack(new byte[4], size, 4),
            Throws.InstanceOf<FormatException>().With.Message.EqualTo($"broken GIF: code size {size}"));
    }
}
