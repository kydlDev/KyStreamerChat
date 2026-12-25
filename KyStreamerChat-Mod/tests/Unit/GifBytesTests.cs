// GifBytesTests.cs - numbers and pieces of a GIF file, and where it ends too early.

using System;
using KyStreamerChat.Core.Gif;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the walk through the bytes of a GIF.</summary>
[TestFixture]
internal sealed class GifBytesTests
{
    [Test]
    public void ANumber_HasTheSmallByteFirst()
    {
        Assert.That(new GifBytes(new byte[] { 0x2C, 0x01 }).NextNumber(), Is.EqualTo(300));
    }

    [Test]
    public void TheLastByte_CanBeTaken_AndNoMore()
    {
        var bytes = new GifBytes(new byte[] { 1, 2, 3 });
        Assert.That(bytes.Take(3), Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(bytes.Next, Throws.InstanceOf<FormatException>().With.Message
            .EqualTo("broken GIF: it ends at 3, 1 more wanted at 3"));
    }

    [Test]
    public void Pieces_ArePutTogether()
    {
        var bytes = new GifBytes(new byte[] { 2, 7, 8, 1, 9, 0, 5 });
        Assert.That(bytes.TakePieces(), Is.EqualTo(new byte[] { 7, 8, 9 }));
        Assert.That(bytes.Next(), Is.EqualTo(5));
    }

    [Test]
    public void APieceThatBreaksOff_IsNamed()
    {
        Assert.That(new GifBytes(new byte[] { 5, 1, 2 }).TakePieces, Throws.InstanceOf<FormatException>().With.Message
            .EqualTo("broken GIF: it ends at 3, 5 more wanted at 1"));
    }
}
