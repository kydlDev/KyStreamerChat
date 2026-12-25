// IrcParser.cs - takes a line of the Twitch chat connection apart.

using System;
using System.Collections.Generic;
using System.Text;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>
///     Reads a line such as <c>@id=1;color=#FF0000 :name!name@name.tmi.twitch.tv PRIVMSG #channel :text</c>. A line
///     that is cut off gives empty parts, never an exception.
/// </summary>
internal static class IrcParser
{
    private const char Space = ' ';

    private static readonly Dictionary<char, char> Escapes = new()
    {
        { ':', ';' }, { 's', ' ' }, { 'r', '\r' }, { 'n', '\n' }
    };

    internal static IrcMessage Parse(string line)
    {
        var message = new IrcMessage();
        string rest = line ?? "";
        if (rest.StartsWith("@", StringComparison.Ordinal))
        {
            ReadTags(message, TakeWord(ref rest).Substring(1));
        }

        if (rest.StartsWith(":", StringComparison.Ordinal))
        {
            string prefix = TakeWord(ref rest).Substring(1);
            int nameEnd = prefix.IndexOf('!');
            message.Sender = nameEnd > 0 ? prefix.Substring(0, nameEnd) : "";
        }

        message.Command = TakeWord(ref rest);
        int text = rest.StartsWith(":", StringComparison.Ordinal)
            ? 0
            : rest.IndexOf(" :", StringComparison.Ordinal) + 1;
        bool hasText = rest.Length > text && rest[text] == ':';
        message.Text = hasText ? rest.Substring(text + 1) : "";
        if (RuleLog.Due("IrcParser.Parse", RuleLog.StatusSeconds))
        {
            RuleLog.Every("IrcParser.Parse", RuleLog.StatusSeconds,
                $"IrcParser.Parse: command={message.Command}, tags={message.Tags.Count}, text={message.Text.Length}");
        }

        return message;
    }

    private static string TakeWord(ref string rest)
    {
        int end = rest.IndexOf(Space);
        string word = end < 0 ? rest : rest.Substring(0, end);
        rest = end < 0 ? "" : rest.Substring(end + 1).TrimStart(Space);
        if (RuleLog.Due("IrcParser.TakeWord", RuleLog.StatusSeconds))
        {
            RuleLog.Every("IrcParser.TakeWord", RuleLog.StatusSeconds,
                $"IrcParser.TakeWord: word={word.Length}, rest={rest.Length} characters");
        }

        return word;
    }

    private static void ReadTags(IrcMessage message, string tags)
    {
        foreach (string tag in tags.Split(';'))
        {
            int equals = tag.IndexOf('=');
            if (equals > 0)
            {
                message.Tags[tag.Substring(0, equals)] = Unescape(tag.Substring(equals + 1));
            }
        }

        if (RuleLog.Due("IrcParser.ReadTags", RuleLog.StatusSeconds))
        {
            RuleLog.Every("IrcParser.ReadTags", RuleLog.StatusSeconds, $"IrcParser.ReadTags: " +
                                                                       $"tags={message.Tags.Count}");
        }
    }

    private static string Unescape(string value)
    {
        var plain = new StringBuilder(value.Length);
        bool escaped = false;
        foreach (char c in value)
        {
            if (escaped)
            {
                plain.Append(Escapes.TryGetValue(c, out char real) ? real : c);
                escaped = false;
            }
            else if (c == '\\')
            {
                escaped = true; // the last character of a cut-off tag stands for nothing
            }
            else
            {
                plain.Append(c);
            }
        }

        if (RuleLog.Due("IrcParser.Unescape", RuleLog.StatusSeconds))
        {
            RuleLog.Every("IrcParser.Unescape", RuleLog.StatusSeconds,
                $"IrcParser.Unescape: {value.Length} -> {plain.Length} characters");
        }

        return plain.ToString();
    }
}
