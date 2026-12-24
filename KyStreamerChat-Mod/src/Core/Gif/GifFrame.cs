// GifFrame.cs - one finished picture of a GIF and how long it is shown.

namespace KyStreamerChat.Core.Gif;

/// <summary>One finished picture of a GIF and how long it is shown.</summary>
internal sealed class GifFrame
{
    /// Four bytes per pixel (red, green, blue, alpha), row by row from the top.
    internal byte[] Pixels { get; set; }

    internal double Seconds { get; set; }
}
