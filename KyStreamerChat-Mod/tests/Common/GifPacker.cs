// GifPacker.cs - packs pixels and whole GIF files, for tests and benchmarks.

using System.Collections.Generic;
using System.Linq;

namespace KyStreamerChat.Tests.Common;

/// <summary>Packs the pixels of a GIF like the usual programs do, and makes whole moving GIFs.</summary>
internal static class GifPacker
{
    // the usual packer: it never clears a full table, it only stops to add to it
    internal static byte[] Pack(IReadOnlyList<byte> pixels, int size)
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

    /// A square moving GIF with 64 colours; the pattern wanders from picture to picture.
    internal static byte[] Moving(int side, int pictures)
    {
        const int colours = 64;
        var file = new List<byte> { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, (byte)side, 0, (byte)side, 0, 0x85, 0, 0 };
        file.AddRange(Enumerable.Range(0, colours * 3).Select(i => (byte)i));
        for (int picture = 0; picture < pictures; picture++)
        {
            byte[] pixels = Enumerable.Range(0, side * side)
                .Select(i => (byte)((i % side / 4 + i / side / 3 + picture) % colours)).ToArray();
            file.AddRange(new byte[] { 0x21, 0xF9, 4, 4, 4, 0, 0, 0 });
            file.AddRange(new byte[] { 0x2C, 0, 0, 0, 0, (byte)side, 0, (byte)side, 0, 0, 6 });
            byte[] packed = Pack(pixels, 6);
            for (int at = 0; at < packed.Length; at += 255)
            {
                byte[] piece = packed.Skip(at).Take(255).ToArray();
                file.Add((byte)piece.Length);
                file.AddRange(piece);
            }

            file.Add(0);
        }

        file.Add(0x3B);
        return file.ToArray();
    }
}
