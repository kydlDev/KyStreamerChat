// LineBuffer.cs - turns the bytes of a network stream into whole text lines.

using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KyStreamerChat.Core;

/// <summary>
///     A network read ends anywhere, also in the middle of a line or a character. The bytes wait here until the line
///     end has come, and only whole lines are decoded.
/// </summary>
internal sealed class LineBuffer
{
    internal const int MostBytes = 65536;
    private const byte LineEnd = (byte)'\n';
    private const char CarriageReturn = '\r';
    private readonly MemoryStream _open = new();

    /// Adds the first <c>count</c> bytes and returns the lines they complete. A line that never ends is dropped.
    internal IReadOnlyList<string> Add(byte[] bytes, int count)
    {
        var lines = new List<string>();
        int from = 0;
        for (int i = 0; i < count; i++)
        {
            if (bytes[i] == LineEnd)
            {
                _open.Write(bytes, from, i - from);
                lines.Add(TakeLine());
                from = i + 1;
            }
        }

        _open.Write(bytes, from, count - from);
        if (_open.Length > MostBytes)
        {
            RuleLog.Verbose($"LineBuffer.Add: dropped a line without an end - bytes={_open.Length}");
            _open.SetLength(0);
        }

        if (RuleLog.Due("LineBuffer.Add", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LineBuffer.Add", RuleLog.StatusSeconds,
                $"LineBuffer.Add: bytes={count}, lines={lines.Count}, waiting={_open.Length}");
        }

        return lines;
    }

    /// Forgets an unfinished line (a new connection starts clean). Returns the number of bytes that were waiting.
    internal long Clear()
    {
        long waiting = _open.Length;
        _open.SetLength(0);
        RuleLog.Verbose($"LineBuffer.Clear: dropped {waiting} bytes");
        return waiting;
    }

    private string TakeLine()
    {
        string line = Encoding.UTF8.GetString(_open.GetBuffer(), 0, (int)_open.Length).TrimEnd(CarriageReturn);
        _open.SetLength(0);
        if (RuleLog.Due("LineBuffer.TakeLine", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LineBuffer.TakeLine", RuleLog.StatusSeconds, $"LineBuffer.TakeLine: length={line.Length}");
        }

        return line;
    }
}
