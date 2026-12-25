// GifLzwTests.cs - what a real packer writes comes out again, pixel by pixel; broken data gives what there is.

using System;
using System.Linq;
using KyStreamerChat.Core.Gif;
using KyStreamerChat.Tests.Common;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the unpacker against a packer that lets the codes grow to 12 bits.</summary>
[TestFixture]
internal sealed class GifLzwTests
{
    [TestCase(1, 3000)]
    [TestCase(2, 20000)]
    [TestCase(4, 9000)]
    [TestCase(8, 7000, Description = "more runs than there are codes")]
    public void WhatWasPacked_ComesOutAgain(int size, int count)
    {
        var random = new Random(size);
        byte[] pixels = Enumerable.Range(0, count).Select(_ => (byte)random.Next(1 << size)).ToArray();
        var unpacker = new GifLzw();
        Assert.That(unpacker.Unpack(GifPacker.Pack(pixels, size), size, count), Is.EqualTo(pixels));
        Assert.That(unpacker.Unpack(GifPacker.Pack(pixels, size), size, count), Is.EqualTo(pixels), "the tables are " +
            "used again");
    }

    [Test]
    public void OneColour_IsOneLongRun()
    {
        byte[] pixels = Enumerable.Repeat((byte)3, 5000).ToArray();
        Assert.That(new GifLzw().Unpack(GifPacker.Pack(pixels, 2), 2, pixels.Length), Is.EqualTo(pixels));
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
