// Emoji.cs - finds the emoji in a text and the picture for each.

using System.Collections.Generic;
using System.Linq;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Finds the emoji in a text and the picture for each. YouTube sends the address of the picture itself; Twitch and
///     Kick only send the character, and the font of the game draws no more than an outline. The pictures are the ones
///     YouTube uses, so an emoji looks the same whatever chat it comes from (user, 2026-12-25).
/// </summary>
internal static class Emoji
{
    private const string Pictures = "https://fonts.gstatic.com/s/e/notoemoji/16.0/";
    private const string Size = "/72.png";
    private const int AsPicture = 0xFE0F; // "draw it as a picture": not a part of the picture's name
    private const int Joiner = 0x200D;
    private const int Keycap = 0x20E3;
    private const int FirstSign = 0xA9;

    // clocks and arrows, weather to dingbats, stars and squares, all the newer pictures
    private static readonly (int First, int Last)[] Signs =
    {
        (0x2300, 0x23FF), (0x2600, 0x27BF), (0x2B00, 0x2BFF), (0x1F000, 0x1F1E5), (0x1F200, 0x1FAFF)
    };

    private static readonly (int First, int Last)[] FlagLetters = { (0x1F1E6, 0x1F1FF) };

    // the colour of the skin, and the letters that make England out of a black flag
    private static readonly (int First, int Last)[] Extras = { (0x1F3FB, 0x1F3FF), (0xE0020, 0xE007F) };

    /// How many characters the emoji that starts here takes, with everything that belongs to it; 0 = there is none.
    internal static int LengthAt(string text, int at)
    {
        int first = CodeAt(text, at);
        int end = at + SizeOf(first);
        if (IsIn(first, FlagLetters))
        {
            end = IsIn(CodeAt(text, end), FlagLetters) ? end + SizeOf(first) : at;
        }
        else if (first == '#' || first == '*' || (first >= '0' && first <= '9'))
        {
            end = SkipAsPicture(text, end);
            end = CodeAt(text, end) == Keycap ? end + 1 : at;
        }
        else
        {
            end = Sign(text, at);
        }

        if (RuleLog.Due("Emoji.LengthAt", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.LengthAt", RuleLog.StatusSeconds, $"Emoji.LengthAt: U+{first:X4} takes {end - at}");
        }

        return end - at;
    }

    /// The address of the picture; empty for a word that is not exactly one emoji.
    internal static string Address(string word)
    {
        string address = "";
        if (word.Length > 0 && LengthAt(word, 0) == word.Length)
        {
            IEnumerable<string> parts = Codes(word).Where(c => c != AsPicture).Select(c => c.ToString("x4"));
            address = Pictures + string.Join("_", parts) + Size;
        }

        if (RuleLog.Due("Emoji.Address", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.Address", RuleLog.StatusSeconds, $"Emoji.Address: '{word}' is '{address}'");
        }

        return address;
    }

    // one sign with its extras, and every sign that is joined to it: a family is one picture. Returns where it ends.
    private static int Sign(string text, int at)
    {
        int end = at, next = at;
        while (next >= 0)
        {
            int code = CodeAt(text, next);
            int after = SkipAsPicture(text, next + SizeOf(code));
            bool asked = code >= FirstSign && after > next + SizeOf(code);
            if (!asked && !IsIn(code, Signs))
            {
                break;
            }

            end = after;
            while (IsIn(CodeAt(text, end), Extras))
            {
                end += SizeOf(CodeAt(text, end));
            }

            next = CodeAt(text, end) == Joiner ? end + 1 : -1;
        }

        if (RuleLog.Due("Emoji.Sign", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.Sign", RuleLog.StatusSeconds, $"Emoji.Sign: from {at} to {end}");
        }

        return end;
    }

    private static int SkipAsPicture(string text, int at)
    {
        int after = CodeAt(text, at) == AsPicture ? at + 1 : at;
        if (RuleLog.Due("Emoji.SkipAsPicture", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.SkipAsPicture", RuleLog.StatusSeconds, $"Emoji.SkipAsPicture: {at} -> {after}");
        }

        return after;
    }

    private static List<int> Codes(string word)
    {
        var codes = new List<int>();
        for (int at = 0; at < word.Length; at += SizeOf(codes[codes.Count - 1]))
        {
            codes.Add(CodeAt(word, at));
        }

        if (RuleLog.Due("Emoji.Codes", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.Codes", RuleLog.StatusSeconds, $"Emoji.Codes: {codes.Count} in {word.Length}");
        }

        return codes;
    }

    // 0 behind the end; half of a pair is only itself
    private static int CodeAt(string text, int at)
    {
        int alone = at < text.Length ? text[at] : 0;
        int code = at + 1 < text.Length && char.IsSurrogatePair(text, at) ? char.ConvertToUtf32(text, at) : alone;
        if (RuleLog.Due("Emoji.CodeAt", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.CodeAt", RuleLog.StatusSeconds, $"Emoji.CodeAt: {at} is U+{code:X4}");
        }

        return code;
    }

    private static int SizeOf(int code)
    {
        int size = code > char.MaxValue ? 2 : 1;
        if (RuleLog.Due("Emoji.SizeOf", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.SizeOf", RuleLog.StatusSeconds, $"Emoji.SizeOf: U+{code:X4} takes {size}");
        }

        return size;
    }

    // a plain letter is answered without a search: nearly every character of a chat is one, and each search is garbage
    private static bool IsIn(int code, (int First, int Last)[] ranges)
    {
        bool found = code >= FirstSign && IsWithin(code, ranges);
        if (RuleLog.Due("Emoji.IsIn", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.IsIn", RuleLog.StatusSeconds, $"Emoji.IsIn: U+{code:X4} {found}");
        }

        return found;
    }

    // a method of its own: the search keeps the code in an object, which is made when a method starts
    private static bool IsWithin(int code, (int First, int Last)[] ranges)
    {
        bool within = ranges.Any(r => code >= r.First && code <= r.Last);
        if (RuleLog.Due("Emoji.IsWithin", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoji.IsWithin", RuleLog.StatusSeconds, $"Emoji.IsWithin: U+{code:X4} {within}");
        }

        return within;
    }
}
