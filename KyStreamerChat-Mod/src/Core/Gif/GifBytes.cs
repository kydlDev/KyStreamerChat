// GifBytes.cs - walks through the bytes of a GIF file.

using System;

namespace KyStreamerChat.Core.Gif;

/// <summary>Walks through the bytes of a GIF file; reading past the end is a <see cref="FormatException" />.</summary>
internal sealed class GifBytes
{
    private const int BitsPerByte = 8;
    private readonly byte[] _bytes;

    internal GifBytes(byte[] bytes)
    {
        _bytes = bytes ?? Array.Empty<byte>();
        RuleLog.Verbose($"GifBytes: length={_bytes.Length}");
    }

    internal int At { get; private set; }

    internal int Next()
    {
        Need(1);
        int value = _bytes[At++];
        if (RuleLog.Due("GifBytes.Next", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifBytes.Next", RuleLog.DetailSeconds, $"GifBytes.Next: returns {value}");
        }

        return value;
    }

    /// Two bytes, the small one first.
    internal int NextNumber()
    {
        int low = Next();
        int number = low | (Next() << BitsPerByte);
        if (RuleLog.Due("GifBytes.NextNumber", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifBytes.NextNumber", RuleLog.DetailSeconds, $"GifBytes.NextNumber: returns {number}");
        }

        return number;
    }

    internal byte[] Take(int count)
    {
        Need(count);
        byte[] part = new byte[count];
        Array.Copy(_bytes, At, part, 0, count);
        At += count;
        if (RuleLog.Due("GifBytes.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifBytes.Take", RuleLog.DetailSeconds, $"GifBytes.Take: count={count}, now at {At}");
        }

        return part;
    }

    /// The data of a block: pieces of up to 255 bytes, each after its length, until a length of zero.
    internal byte[] TakePieces()
    {
        int start = At, total = 0;
        for (int length = Next(); length > 0; length = Next())
        {
            Need(length);
            At += length;
            total += length;
        }

        // the pieces are put together in one go: an emote has a hundred pictures, and each has dozens of pieces
        byte[] all = new byte[total];
        int to = 0;
        while (to < total)
        {
            int length = _bytes[start];
            Array.Copy(_bytes, start + 1, all, to, length);
            start += length + 1;
            to += length;
        }

        if (RuleLog.Due("GifBytes.TakePieces", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifBytes.TakePieces", RuleLog.DetailSeconds, $"GifBytes.TakePieces: {total} bytes");
        }

        return all;
    }

    private void Need(int count)
    {
        if (At + count > _bytes.Length)
        {
            throw new FormatException($"broken GIF: it ends at {_bytes.Length}, {count} more wanted at {At}");
        }

        if (RuleLog.Due("GifBytes.Need", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifBytes.Need", RuleLog.DetailSeconds, $"GifBytes.Need: {count} at {At} are there");
        }
    }
}
