// TextCleaner.cs - makes the text of a viewer safe to show in the chat box.

using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Viewers can type anything. Without this a text such as <c>&lt;size=500&gt;</c> would be read as formatting,
///     stacked accents would run over the lines above, and a line break would push other messages out of the box.
/// </summary>
internal static class TextCleaner
{
    // far more than a platform allows (500 on Twitch and Kick, an emoji counts for more): a message is never cut, this
    // only stops what cannot be a chat message
    internal const int MostCharacters = 3000;
    private const int MostMarks = 2;
    private const char Joiner = '\u200D';
    private const char AsPicture = '\uFE0F';
    private const string PlainBracket = "<noparse><</noparse>";

    /// The text as it can go into the box: one line, no formatting, at most MostCharacters of the viewer's characters.
    internal static string Clean(string text)
    {
        string clean = Escape(Tidy(text));
        if (RuleLog.Due("TextCleaner.Clean", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.Clean", RuleLog.StatusSeconds, $"TextCleaner.Clean: length={clean.Length}");
        }

        return clean;
    }

    /// Formatting a viewer typed is shown as it was typed, it does nothing.
    internal static string Escape(string text)
    {
        string plain = text.Replace("<", PlainBracket);
        if (RuleLog.Due("TextCleaner.Escape", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.Escape", RuleLog.StatusSeconds,
                $"TextCleaner.Escape: length {text.Length} -> {plain.Length}");
        }

        return plain;
    }

    /// One line of at most MostCharacters, without stacked accents. Not safe to show yet: see Escape.
    internal static string Tidy(string text)
    {
        string source = Shorten(text ?? "");
        var clean = new StringBuilder(source.Length);
        int marks = 0;
        // unseen characters are left out first: they could hide a stack of accents
        foreach (char c in source.Where((c, i) => !IsUnseen(c) || JoinsEmoji(source, i)))
        {
            marks = IsMark(c) ? marks + 1 : 0;
            if (marks <= MostMarks)
            {
                Append(clean, c);
            }
        }

        string result = clean.ToString().Trim();
        if (RuleLog.Due("TextCleaner.Tidy", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.Tidy", RuleLog.StatusSeconds,
                $"TextCleaner.Tidy: length {source.Length} -> {result.Length}");
        }

        return result;
    }

    private static string Shorten(string text)
    {
        int length = Math.Min(text.Length, MostCharacters);
        // half of an emoji is not a character
        if (length > 0 && length < text.Length && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        string result = text.Substring(0, length);
        if (RuleLog.Due("TextCleaner.Shorten", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.Shorten", RuleLog.StatusSeconds,
                $"TextCleaner.Shorten: {text.Length} -> {result.Length} characters");
        }

        return result;
    }

    private static void Append(StringBuilder clean, char c)
    {
        if (char.IsControl(c) || char.IsWhiteSpace(c))
        {
            AppendSpace(clean);
        }
        else
        {
            clean.Append(c);
        }

        if (RuleLog.Due("TextCleaner.Append", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.Append", RuleLog.StatusSeconds, $"TextCleaner.Append: length={clean.Length}");
        }
    }

    private static void AppendSpace(StringBuilder clean)
    {
        if (clean.Length > 0 && clean[clean.Length - 1] != ' ')
        {
            clean.Append(' ');
        }

        if (RuleLog.Due("TextCleaner.AppendSpace", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.AppendSpace", RuleLog.StatusSeconds,
                $"TextCleaner.AppendSpace: length={clean.Length}");
        }
    }

    private static bool IsUnseen(char c)
    {
        UnicodeCategory kind = CharUnicodeInfo.GetUnicodeCategory(c);
        if (RuleLog.Due("TextCleaner.IsUnseen", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.IsUnseen", RuleLog.StatusSeconds, $"TextCleaner.IsUnseen: {kind}");
        }

        return kind == UnicodeCategory.Format;
    }

    // a family is several emoji with an unseen character between them; without it they would be separate pictures
    private static bool JoinsEmoji(string text, int at)
    {
        bool between = text[at] == Joiner && at > 0 && at + 1 < text.Length;
        char before = between ? text[at - 1] : ' ';
        char after = between ? text[at + 1] : ' ';
        bool ends = char.IsLowSurrogate(before) || before == AsPicture || IsSign(before);
        bool starts = char.IsHighSurrogate(after) || IsSign(after);
        bool joins = ends && starts;
        if (RuleLog.Due("TextCleaner.JoinsEmoji", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.JoinsEmoji", RuleLog.StatusSeconds, $"TextCleaner.JoinsEmoji: {at} {joins}");
        }

        return joins;
    }

    private static bool IsSign(char c)
    {
        bool sign = c >= '\u2600' && c <= '\u27BF';
        if (RuleLog.Due("TextCleaner.IsSign", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.IsSign", RuleLog.StatusSeconds, $"TextCleaner.IsSign: U+{(int)c:X4} {sign}");
        }

        return sign;
    }

    private static bool IsMark(char c)
    {
        UnicodeCategory kind = CharUnicodeInfo.GetUnicodeCategory(c);
        bool mark = kind == UnicodeCategory.NonSpacingMark || kind == UnicodeCategory.EnclosingMark;
        if (RuleLog.Due("TextCleaner.IsMark", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TextCleaner.IsMark", RuleLog.StatusSeconds, $"TextCleaner.IsMark: {kind} -> {mark}");
        }

        return mark;
    }
}
