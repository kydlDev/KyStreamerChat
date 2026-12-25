// WritableText.cs - leaves out the characters the font of the game cannot draw.

using System;
using System.Collections.Generic;
using System.Text;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Leaves out the characters the font of the game cannot draw. Viewers post pictures made of hundreds of dots; the
///     game draws a box for each of them and writes a warning into its log, every time the text changes. One such
///     message was enough to make the game stand still for almost two seconds (lab run of 2026-12-25).
/// </summary>
internal sealed class WritableText
{
    private const int FirstToAsk = 128; // every font has the plain letters, and all formatting is made of them
    private const char Space = ' ';
    private readonly Func<string, bool> _canDraw;
    private readonly Dictionary<int, bool> _known = new();

    /// <c>canDraw</c> is asked once for every character that comes up.
    internal WritableText(Func<string, bool> canDraw)
    {
        _canDraw = canDraw;
        RuleLog.Verbose($"WritableText: made, asks the font from U+{FirstToAsk:X4} on");
    }

    /// The text without what cannot be drawn; no second space stays where something was between two of them.
    internal string Keep(string text)
    {
        var kept = new StringBuilder(text.Length);
        bool gap = false;
        int i = 0;
        while (i < text.Length)
        {
            int length = char.IsSurrogatePair(text, i) ? 2 : 1;
            bool draws = Draws(text, i, length);
            bool doubled = gap && text[i] == Space && (kept.Length == 0 || kept[kept.Length - 1] == Space);
            if (draws && !doubled)
            {
                kept.Append(text, i, length);
            }

            gap = !draws || doubled;
            i += length;
        }

        if (RuleLog.Due("WritableText.Keep", RuleLog.StatusSeconds))
        {
            RuleLog.Every("WritableText.Keep", RuleLog.StatusSeconds,
                $"WritableText.Keep: length {text.Length} -> {kept.Length}, characters known={_known.Count}");
        }

        return kept.ToString();
    }

    private bool Draws(string text, int at, int length)
    {
        int code = length > 1 ? char.ConvertToUtf32(text, at) : text[at];
        bool draws = code < FirstToAsk;
        if (!draws && !_known.TryGetValue(code, out draws))
        {
            // half of an emoji is not a character
            draws = (length > 1 || !char.IsSurrogate(text[at])) && _canDraw(text.Substring(at, length));
            _known.Add(code, draws);
        }

        if (RuleLog.Due("WritableText.Draws", RuleLog.StatusSeconds))
        {
            RuleLog.Every("WritableText.Draws", RuleLog.StatusSeconds, $"WritableText.Draws: U+{code:X4} {draws}");
        }

        return draws;
    }
}
