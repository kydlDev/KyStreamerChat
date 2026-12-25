// GifSheetMemoryTests.cs - the pixels of an emote leave the memory, the times of its pictures stay.

using KyStreamerChat.Core.Gif;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>An emote is shown for hours, its pixels are needed once.</summary>
[TestFixture]
internal sealed class GifSheetMemoryTests
{
    [Test]
    public void Forget_FreesThePixels_AndTheAnimationGoesOn()
    {
        var sheet = GifSheet.Of(new GifImage
        {
            Width = 1,
            Height = 1,
            Frames = new[]
            {
                new GifFrame { Pixels = new byte[4], Seconds = 1d }, new GifFrame { Pixels = new byte[4], Seconds = 1d }
            }
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Forget(), Is.EqualTo(8));
            Assert.That(sheet.Pixels, Is.Null);
            Assert.That(sheet.Forget(), Is.Zero, "nothing left to free");
            Assert.That(sheet.PictureAt(1.5d), Is.EqualTo(1));
            Assert.That(sheet.Width * sheet.Height, Is.EqualTo(2));
        }
    }
}
