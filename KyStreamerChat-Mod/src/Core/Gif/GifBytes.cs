// GifBytes.cs - walks through the bytes of a GIF file.

using System;
using System.IO;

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
        int value = Take(1)[0];
        if (RuleLog.IsOn())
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
        if (RuleLog.IsOn())
        {
            RuleLog.Every("GifBytes.NextNumber", RuleLog.DetailSeconds, $"GifBytes.NextNumber: returns {number}");
        }

        return number;
    }

    internal byte[] Take(int count)
    {
        if (At + count > _bytes.Length)
        {
            throw new FormatException($"broken GIF: it ends at {_bytes.Length}, {count} more wanted at {At}");
        }

        byte[] part = new byte[count];
        Array.Copy(_bytes, At, part, 0, count);
        At += count;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("GifBytes.Take", RuleLog.DetailSeconds, $"GifBytes.Take: count={count}, now at {At}");
        }

        return part;
    }

    /// The data of a block: pieces of up to 255 bytes, each after its length, until a length of zero.
    internal byte[] TakePieces()
    {
        using var all = new MemoryStream();
        for (int length = Next(); length > 0; length = Next())
        {
            all.Write(Take(length), 0, length);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("GifBytes.TakePieces", RuleLog.DetailSeconds, $"GifBytes.TakePieces: {all.Length} bytes");
        }

        return all.ToArray();
    }
}
