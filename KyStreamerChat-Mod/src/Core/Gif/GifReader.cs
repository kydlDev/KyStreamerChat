// GifReader.cs - turns a GIF file into finished pictures.

using System;
using System.Text;

namespace KyStreamerChat.Core.Gif;

/// <summary>
///     Turns a GIF file into finished pictures: a GIF only stores what changes from one picture to the next. A file
///     that breaks off gives the pictures before the break. Slow for big emotes: call it on a background task.
/// </summary>
internal sealed class GifReader
{
    internal const int MostSide = 512;

    // like the browsers: "no time" and one hundredth of a second mean a tenth of a second
    internal const double UsualSeconds = 0.1d;
    private const string Name = "GIF";
    private const int BitsPerByte = 8;
    private const int UnusedBytes = 2; // background colour and pixel shape: no browser uses them
    private const int DelayHigh = 2, SeeThroughColour = 3, Blue = 2;
    private const int ShortestDelay = 2;
    private const double HundredthsPerSecond = 100d;
    private const int BytesPerPixel = 4, BytesPerColour = 3, SignatureLength = 6;
    private const int Extension = 0x21, Control = 0xF9, Picture = 0x2C, End = 0x3B;
    private const int HasColours = 0x80, ColourBits = 0x07, Interlaced = 0x40, SeeThrough = 0x01;
    private const int DisposalShift = 2, DisposalBits = 0x07, ClearAfter = 2, RestoreAfter = 3;
    private const byte Solid = 255;
    private static readonly int[] RowStart = { 0, 4, 2, 1 };
    private static readonly int[] RowStep = { 8, 8, 4, 2 };

    private readonly GifBytes _bytes;
    private readonly GifFrames _frames;
    private readonly GifLzw _unpacker = new();
    private byte[] _canvas;
    private byte[] _colours;
    private int _delay;
    private int _disposal;
    private int _height;
    private int _seeThrough = -1;
    private int _width;

    private GifReader(byte[] file, int mostFrames)
    {
        _bytes = new GifBytes(file);
        _frames = new GifFrames(mostFrames);
        RuleLog.Verbose($"GifReader: length={file?.Length ?? 0}, at most {mostFrames} pictures");
    }

    /// Returns the pictures, at most <c>mostFrames</c>. No picture at all is a <see cref="FormatException" />.
    internal static GifImage Read(byte[] file, int mostFrames)
    {
        var reader = new GifReader(file, mostFrames);
        try
        {
            reader.ReadHeader();
            reader.ReadBlocks();
        }
        catch (FormatException ex) when (reader._frames.Kept.Count > 0)
        {
            RuleLog.Verbose($"GifReader.Read: {ex.GetType().FullName}: {ex.Message} - the pictures so far are used");
        }

        if (reader._frames.Kept.Count == 0)
        {
            throw new FormatException("broken GIF: no picture in it");
        }

        RuleLog.Verbose($"GifReader.Read: returns {reader._frames.Kept.Count} of {reader._width} x {reader._height}");
        return new GifImage { Width = reader._width, Height = reader._height, Frames = reader._frames.Kept };
    }

    private void ReadHeader()
    {
        byte[] signature = _bytes.Take(SignatureLength);
        if (Encoding.ASCII.GetString(signature, 0, Name.Length) != Name)
        {
            throw new FormatException("this is not a GIF");
        }

        _width = _bytes.NextNumber();
        _height = _bytes.NextNumber();
        if (_width < 1 || _height < 1 || _width > MostSide || _height > MostSide)
        {
            throw new FormatException($"broken GIF: {_width} x {_height}");
        }

        int flags = _bytes.Next();
        _bytes.Take(UnusedBytes);
        _colours = ReadColours(flags);
        _canvas = new byte[_width * _height * BytesPerPixel];
        RuleLog.Verbose($"GifReader.ReadHeader: {_width} x {_height}, colours={_colours != null}");
    }

    private byte[] ReadColours(int flags)
    {
        bool has = (flags & HasColours) != 0;
        byte[] colours = has ? _bytes.Take(BytesPerColour << ((flags & ColourBits) + 1)) : null;
        if (RuleLog.Due("GifReader.ReadColours", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifReader.ReadColours", RuleLog.DetailSeconds, $"GifReader.ReadColours: has={has}");
        }

        return colours;
    }

    private void ReadBlocks()
    {
        int kind = _bytes.Next();
        while (kind != End)
        {
            switch (kind)
            {
                case Extension:
                    ReadExtension();
                    break;
                case Picture:
                    ReadPicture();
                    break;
                default:
                    throw new FormatException($"broken GIF: block {kind}");
            }

            kind = _bytes.Next();
        }

        RuleLog.Verbose($"GifReader.ReadBlocks: until {_bytes.At}");
    }

    private void ReadExtension()
    {
        int kind = _bytes.Next();
        byte[] data = _bytes.TakePieces();
        if (kind == Control && data.Length >= BytesPerPixel)
        {
            _disposal = (data[0] >> DisposalShift) & DisposalBits;
            _delay = data[1] | (data[DelayHigh] << BitsPerByte);
            _seeThrough = (data[0] & SeeThrough) != 0 ? data[SeeThroughColour] : -1;
        }

        if (RuleLog.Due("GifReader.ReadExtension", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifReader.ReadExtension", RuleLog.DetailSeconds,
                $"GifReader.ReadExtension: kind={kind}, delay={_delay}, disposal={_disposal}");
        }
    }

    private void ReadPicture()
    {
        int left = _bytes.NextNumber(), top = _bytes.NextNumber();
        int width = _bytes.NextNumber(), height = _bytes.NextNumber();
        int flags = _bytes.Next();
        byte[] colours = ReadColours(flags) ?? _colours;
        int codeSize = _bytes.Next();
        if (colours == null || left + width > _width || top + height > _height)
        {
            throw new FormatException($"broken GIF: picture {width} x {height} at {left}, {top}");
        }

        byte[] pixels = _unpacker.Unpack(_bytes.TakePieces(), codeSize, width * height);
        byte[] before = _disposal == RestoreAfter ? (byte[])_canvas.Clone() : null;
        int[] rows = Rows(height, (flags & Interlaced) != 0);
        for (int y = 0; y < height; y++)
        {
            Draw(pixels, y * width, width, ((top + rows[y]) * _width + left) * BytesPerPixel, colours);
        }

        _frames.Add(_canvas, _delay < ShortestDelay ? UsualSeconds : _delay / HundredthsPerSecond);
        CleanUp(before, left, top, width, height);
        if (RuleLog.Due("GifReader.ReadPicture", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifReader.ReadPicture", RuleLog.DetailSeconds,
                $"GifReader.ReadPicture: {width} x {height} at {left}, {top}, kept={_frames.Kept.Count}");
        }
    }

    // the order in which the rows are stored
    private static int[] Rows(int height, bool interlaced)
    {
        int[] rows = new int[height];
        int at = 0;
        for (int pass = 0; interlaced && pass < RowStart.Length; pass++)
        {
            for (int y = RowStart[pass]; y < height; y += RowStep[pass])
            {
                rows[at++] = y;
            }
        }

        for (; at < height; at++)
        {
            rows[at] = at;
        }

        if (RuleLog.Due("GifReader.Rows", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifReader.Rows", RuleLog.DetailSeconds,
                $"GifReader.Rows: height={height}, interlaced={interlaced}");
        }

        return rows;
    }

    private void Draw(byte[] pixels, int from, int count, int to, byte[] colours)
    {
        for (int i = 0; i < count; i++)
        {
            int number = pixels[from + i], colour = number * BytesPerColour, target = to + i * BytesPerPixel;
            if (number != _seeThrough && colour + Blue < colours.Length)
            {
                _canvas[target] = colours[colour];
                _canvas[target + 1] = colours[colour + 1];
                _canvas[target + Blue] = colours[colour + Blue];
                _canvas[target + BytesPerColour] = Solid;
            }
        }

        if (RuleLog.Due("GifReader.Draw", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifReader.Draw", RuleLog.DetailSeconds, $"GifReader.Draw: {count} pixels to {to}");
        }
    }

    // what the picture leaves behind for the next one
    private void CleanUp(byte[] before, int left, int top, int width, int height)
    {
        _canvas = before ?? _canvas;
        for (int y = top; _disposal == ClearAfter && y < top + height; y++)
        {
            Array.Clear(_canvas, (y * _width + left) * BytesPerPixel, width * BytesPerPixel);
        }

        if (RuleLog.Due("GifReader.CleanUp", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifReader.CleanUp", RuleLog.DetailSeconds,
                $"GifReader.CleanUp: disposal={_disposal}, restored={before != null}");
        }

        _disposal = 0;
        _delay = 0;
        _seeThrough = -1;
    }
}
