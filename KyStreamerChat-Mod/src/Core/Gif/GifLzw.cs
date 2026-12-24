// GifLzw.cs - unpacks the pixels of one GIF picture.

using System;

namespace KyStreamerChat.Core.Gif;

/// <summary>Unpacks the pixels of one GIF picture (LZW, the packing every GIF uses).</summary>
internal static class GifLzw
{
    private const int MostBits = 12;
    private const int MostCodes = 1 << MostBits;
    private const int BitsPerByte = 8;
    private const int None = -1;

    /// Returns one colour number per pixel; pixels a broken picture does not have stay 0.
    internal static byte[] Unpack(byte[] packed, int codeSize, int pixels)
    {
        if (codeSize < 1 || codeSize > BitsPerByte)
        {
            throw new FormatException($"broken GIF: code size {codeSize}");
        }

        byte[] result = new byte[pixels];
        int[] before = new int[MostCodes]; // the code this one continues
        byte[] last = new byte[MostCodes]; // the pixel it adds
        byte[] turned = new byte[MostCodes + 1]; // a run of pixels comes out back to front
        int clear = 1 << codeSize, end = clear + 1;
        int next = end + 1, bits = codeSize + 1, previous = None, first = 0;
        int written = 0, at = 0, held = 0, heldBits = 0;
        for (int i = 0; i < clear; i++)
        {
            last[i] = (byte)i;
        }

        while (written < pixels)
        {
            while (heldBits < bits && at < packed.Length)
            {
                held |= packed[at++] << heldBits;
                heldBits += BitsPerByte;
            }

            int code = held & ((1 << bits) - 1);
            bool usable = heldBits >= bits && code != end && (code <= next || code == clear);
            if (!usable || (previous == None && code > end))
            {
                break; // the end, or a picture that is cut off
            }

            held >>= bits;
            heldBits -= bits;
            if (code == clear)
            {
                next = end + 1;
                bits = codeSize + 1;
                previous = None;
                continue;
            }

            int count = 0, walk = code;
            if (code == next)
            {
                turned[count++] = (byte)first; // the code that is only being made: the run before plus its first pixel
                walk = previous;
            }

            for (; walk > end; walk = before[walk])
            {
                turned[count++] = last[walk];
            }

            first = last[walk];
            turned[count++] = (byte)first;
            while (count > 0 && written < pixels)
            {
                result[written++] = turned[--count];
            }

            if (previous != None && next < MostCodes)
            {
                before[next] = previous;
                last[next++] = (byte)first;
                bits += next == 1 << bits && bits < MostBits ? 1 : 0;
            }

            previous = code;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("GifLzw.Unpack", RuleLog.DetailSeconds, $"GifLzw.Unpack: {written} of {pixels} pixels");
        }

        return result;
    }
}
