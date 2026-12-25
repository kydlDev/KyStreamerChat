// ChatLines.cs - builds the text of the chat box from the messages.

using System;
using System.Collections.Generic;
using System.Text;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>Builds the text of the chat box: one line per message, oldest first, the name in its colour.</summary>
internal static class ChatLines
{
    /// Marks a name in the text, so the box finds it and draws a dark plate behind it.
    internal const string NameLink = "name";

    /// The same for a message that is meant for the streamer: the whole message gets a coloured strip too.
    internal const string ForStreamerLink = "streamer";

    /// The same for a message that comes with a subscription, a gift or a donation.
    internal const string SupportLink = "support";

    /// The same for a raid.
    internal const string RaidLink = "raid";

    /// The text of all messages; the game's own lines only when <c>withGameLines</c> is set. <c>before</c> writes the
    /// icons before a name, <c>said</c> turns the words of a viewer into pictures; null = no icons, only words.
    /// <c>support</c> says what the viewer did for the streamer; it stands right after the name.
    internal static string Build(IReadOnlyList<ChatMessage> messages, bool withGameLines,
        Func<ChatMessage, string> before = null, Func<ChatMessage, string> said = null,
        Func<ChatMessage, string> support = null)
    {
        var text = new StringBuilder();
        int lines = 0;
        foreach (ChatMessage message in messages)
        {
            if (withGameLines || message.Platform != ChatPlatform.Game)
            {
                text.Append(lines == 0 ? "" : "\n").Append(Line(message, before, said, support));
                lines++;
            }
        }

        if (RuleLog.Due("ChatLines.Build", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ChatLines.Build", RuleLog.StatusSeconds,
                $"ChatLines.Build: lines={lines} of {messages.Count}, length={text.Length}");
        }

        return text.ToString();
    }

    /// When the newest shown message arrived, in seconds; a very old time when there is none.
    internal static double NewestAt(IReadOnlyList<ChatMessage> messages, bool withGameLines)
    {
        double newest = double.NegativeInfinity;
        for (int i = messages.Count - 1; i >= 0 && double.IsNegativeInfinity(newest); i--)
        {
            if (withGameLines || messages[i].Platform != ChatPlatform.Game)
            {
                newest = messages[i].At;
            }
        }

        if (RuleLog.Due("ChatLines.NewestAt", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ChatLines.NewestAt", RuleLog.StatusSeconds, $"ChatLines.NewestAt: returns {newest:0.0} s");
        }

        return newest;
    }

    private static string Line(ChatMessage message, Func<ChatMessage, string> before, Func<ChatMessage, string> said,
        Func<ChatMessage, string> support)
    {
        string line = message.Text; // a line of the game chat is formatted by the game already
        if (message.Platform != ChatPlatform.Game)
        {
            string icons = before == null ? "" : before(message);
            string colour = NameColour.Of(message.Colour, message.Author);
            string words = said == null ? TextCleaner.Clean(message.Text) : said(message);
            string did = message.Support == SupportKind.None || support == null ? "" : " " + support(message);
            string end = words.Length > 0 || did.Length == 0 ? ":" : ""; // nothing follows "gifted 5 subscriptions"
            string name = $"<color={colour}><b>{TextCleaner.Clean(message.Author)}</b></color>{did}{end}";
            line = $"{icons}<link=\"{Link(message)}\">{name}</link> {words}";
        }

        if (RuleLog.Due("ChatLines.Line", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ChatLines.Line", RuleLog.StatusSeconds,
                $"ChatLines.Line: platform={message.Platform}, length={line.Length}");
        }

        return line;
    }

    private static string Link(ChatMessage message)
    {
        string link = message.IsForStreamer ? ForStreamerLink : NameLink;
        link = message.Support == SupportKind.None ? link : SupportLink;
        link = message.Support == SupportKind.Raid ? RaidLink : link;
        if (RuleLog.Due("ChatLines.Link", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ChatLines.Link", RuleLog.StatusSeconds, $"ChatLines.Link: returns {link}");
        }

        return link;
    }
}
