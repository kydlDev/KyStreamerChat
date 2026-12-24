// GifImage.cs - a GIF taken apart into finished pictures.

using System.Collections.Generic;

namespace KyStreamerChat.Core.Gif;

/// <summary>A GIF taken apart into finished pictures.</summary>
internal sealed class GifImage
{
    internal int Width { get; set; }
    internal int Height { get; set; }
    internal IReadOnlyList<GifFrame> Frames { get; set; }
}
