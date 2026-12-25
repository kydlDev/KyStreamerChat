// GifLzw.cs - unpacks the pixels of one GIF picture.

using System;

namespace KyStreamerChat.Core.Gif;

/// <summary>
///     Unpacks the pixels of the pictures of one GIF (LZW, the packing every GIF uses). The tables are used again for
///     the next picture. Not for two tasks at the same time.
/// </summary>
internal sealed class GifLzw
{
    private const int MostBits = 12;
    private const int MostCodes = 1 << MostBits;
    private const int BitsPerByte = 8;
    private const int None = -1;
    private readonly int[] _before = new int[MostCodes]; // the code this one continues
    private readonly byte[] _last = new byte[MostCodes]; // the pixel it adds
    private readonly byte[] _turned = new byte[MostCodes + 1]; // a run of pixels comes out back to front
    private int _at;
    private int _bits;
    private int _clear;
    private int _codeSize;
    private byte _first;
    private int _held;
    private int _heldBits;
    private int _next;
    private byte[] _packed;
    private int _previous;
    private byte[] _result;
    private int _written;

    private int End => _clear + 1;

    /// Returns one colour number per pixel; pixels a broken picture does not have stay 0.
    internal byte[] Unpack(byte[] packed, int codeSize, int pixels)
    {
        if (codeSize < 1 || codeSize > BitsPerByte)
        {
            throw new FormatException($"broken GIF: code size {codeSize}");
        }

        (_packed, _codeSize, _result) = (packed, codeSize, new byte[pixels]);
        (_at, _held, _heldBits, _written, _first) = (0, 0, 0, 0, 0);
        _clear = 1 << codeSize;
        for (int i = 0; i < _clear; i++)
        {
            _last[i] = (byte)i;
        }

        StartOver();
        for (int code = NextCode(); code != None; code = NextCode())
        {
            if (code == _clear)
            {
                StartOver();
            }
            else
            {
                Write(code);
            }
        }

        if (RuleLog.Due("GifLzw.Unpack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifLzw.Unpack", RuleLog.DetailSeconds, $"GifLzw.Unpack: {_written} of {pixels} pixels");
        }

        return _result;
    }

    // forgets all codes but the plain pixels
    private void StartOver()
    {
        _next = End + 1;
        _bits = _codeSize + 1;
        _previous = None;
        if (RuleLog.Due("GifLzw.StartOver", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifLzw.StartOver", RuleLog.DetailSeconds, $"GifLzw.StartOver: at {_at}, {_bits} bits");
        }
    }

    // None at the end, and when the picture is cut off or broken
    private int NextCode()
    {
        while (_heldBits < _bits && _at < _packed.Length)
        {
            _held |= _packed[_at++] << _heldBits;
            _heldBits += BitsPerByte;
        }

        int code = _held & ((1 << _bits) - 1);
        bool there = _written < _result.Length && _heldBits >= _bits && code != End;
        int highest = _previous == None ? _clear : _next; // a run has to start with a plain pixel
        if (there && code <= highest)
        {
            _held >>= _bits;
            _heldBits -= _bits;
        }
        else
        {
            code = None;
        }

        if (RuleLog.Due("GifLzw.NextCode", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifLzw.NextCode", RuleLog.DetailSeconds, $"GifLzw.NextCode: {code}, {_heldBits} bits left");
        }

        return code;
    }

    private void Write(int code)
    {
        int count = 0, walk = code;
        if (code == _next)
        {
            _turned[count++] = _first; // the code that is only being made: the run before plus its first pixel
            walk = _previous;
        }

        for (; walk > End; walk = _before[walk])
        {
            _turned[count++] = _last[walk];
        }

        _first = _last[walk];
        _turned[count++] = _first;
        while (count > 0 && _written < _result.Length)
        {
            _result[_written++] = _turned[--count];
        }

        Remember();
        _previous = code;
        if (RuleLog.Due("GifLzw.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifLzw.Write", RuleLog.DetailSeconds, $"GifLzw.Write: {code}, now {_written} pixels");
        }
    }

    // the run before plus the first pixel of this one is a new code
    private void Remember()
    {
        if (_previous != None && _next < MostCodes)
        {
            _before[_next] = _previous;
            _last[_next++] = _first;
        }

        // with two colours the codes grow after the first pixel already, before there is a new code
        _bits += _next == 1 << _bits && _bits < MostBits ? 1 : 0;
        if (RuleLog.Due("GifLzw.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifLzw.Remember", RuleLog.DetailSeconds, $"GifLzw.Remember: next={_next}, {_bits} bits");
        }
    }
}
