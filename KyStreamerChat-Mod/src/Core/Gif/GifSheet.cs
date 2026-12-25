// GifSheet.cs - all pictures of a GIF on one sheet, ready to become one texture.

using System;
using System.Linq;

namespace KyStreamerChat.Core.Gif;

/// <summary>
///     All pictures of a GIF side by side on one sheet: one texture per emote, and showing the next picture only moves
///     the part that is seen.
/// </summary>
internal sealed class GifSheet
{
    private const int BytesPerPixel = 4;
    private readonly double[] _ends;

    private GifSheet(GifImage gif)
    {
        int count = gif.Frames.Count;
        PictureWidth = gif.Width;
        PictureHeight = gif.Height;
        Columns = Math.Min(count, (int)Math.Ceiling(Math.Sqrt(count * (double)gif.Height / gif.Width)));
        Rows = (count + Columns - 1) / Columns;
        Pixels = new byte[Width * Height * BytesPerPixel];
        _ends = new double[count];
        double end = 0d;
        for (int i = 0; i < count; i++)
        {
            end += gif.Frames[i].Seconds;
            _ends[i] = end;
            Copy(gif.Frames[i].Pixels, i);
        }

        RuleLog.Verbose($"GifSheet: {count} pictures, {Columns} x {Rows}, {end:0.00} s");
    }

    internal int PictureWidth { get; }
    internal int PictureHeight { get; }
    internal int Columns { get; }
    internal int Rows { get; }
    internal int Width => Columns * PictureWidth;
    internal int Height => Rows * PictureHeight;
    internal int Count => _ends.Length;

    /// Four bytes per pixel, row by row from the bottom, the way Unity wants a texture. Null after Forget.
    internal byte[] Pixels { get; private set; }

    internal static GifSheet Of(GifImage gif)
    {
        if (gif?.Frames == null || !gif.Frames.Any())
        {
            throw new ArgumentException("a sheet needs at least one picture", nameof(gif));
        }

        var sheet = new GifSheet(gif);
        RuleLog.Verbose($"GifSheet.Of: returns {sheet.Width} x {sheet.Height}");
        return sheet;
    }

    /// Once a texture has the pixels nobody needs them here any more: some MB for every emote. Returns how many bytes
    /// are free again.
    internal int Forget()
    {
        int bytes = Pixels?.Length ?? 0;
        Pixels = null;
        RuleLog.Verbose($"GifSheet.Forget: {bytes} bytes of {Count} pictures");
        return bytes;
    }

    /// Which picture is shown at this time; the animation starts again after the last one.
    internal int PictureAt(double seconds)
    {
        double length = _ends[_ends.Length - 1];
        double at = length > 0d ? seconds % length : 0d;
        int found = Array.BinarySearch(_ends, at);
        int picture = Math.Min(found >= 0 ? found + 1 : ~found, _ends.Length - 1);
        if (RuleLog.Due("GifSheet.PictureAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifSheet.PictureAt", RuleLog.DetailSeconds, $"GifSheet.PictureAt: {at:0.00} s is {picture}");
        }

        return picture;
    }

    /// Left edge of a picture on the sheet, in pixels.
    internal int LeftOf(int picture)
    {
        int left = picture % Columns * PictureWidth;
        if (RuleLog.Due("GifSheet.LeftOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifSheet.LeftOf", RuleLog.DetailSeconds, $"GifSheet.LeftOf: {picture} is at {left}");
        }

        return left;
    }

    /// Lower edge of a picture on the sheet, in pixels from the bottom.
    internal int BottomOf(int picture)
    {
        int bottom = (Rows - 1 - picture / Columns) * PictureHeight;
        if (RuleLog.Due("GifSheet.BottomOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifSheet.BottomOf", RuleLog.DetailSeconds, $"GifSheet.BottomOf: {picture} is at {bottom}");
        }

        return bottom;
    }

    private void Copy(byte[] picture, int number)
    {
        int left = LeftOf(number), bottom = BottomOf(number), bytes = PictureWidth * BytesPerPixel;
        for (int y = 0; y < PictureHeight; y++)
        {
            int to = ((bottom + PictureHeight - 1 - y) * Width + left) * BytesPerPixel;
            Array.Copy(picture, y * bytes, Pixels, to, bytes);
        }

        if (RuleLog.Due("GifSheet.Copy", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifSheet.Copy", RuleLog.DetailSeconds, $"GifSheet.Copy: {number} to {left}, {bottom}");
        }
    }
}
