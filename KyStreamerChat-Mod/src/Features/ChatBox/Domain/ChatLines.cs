// ChatLines.cs - builds the text of the chat box from the messages.

using System;
using System.Collections.Generic;
using System.Text;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>Builds the text of the chat box: one line per message, oldest first, the name in its colour.</summary>
internal static class ChatLines
{
    /// The text of all messages; the game's own lines only when <c>withGameLines</c> is set. <c>withPlatform</c> puts
    /// the platform in front of the name (more than one platform is on). <c>withEmotes</c> turns the words of a viewer
    /// into pictures; null = they stay words.
    internal static string Build(IReadOnlyList<ChatMessage> messages, bool withGameLines, bool withPlatform,
        Func<string, string> withEmotes = null)
    {
        var text = new StringBuilder();
        int lines = 0;
        foreach (ChatMessage message in messages)
        {
            if (withGameLines || message.Platform != ChatPlatform.Game)
            {
                text.Append(lines == 0 ? "" : "\n").Append(Line(message, withPlatform, withEmotes));
                lines++;
            }
        }

        if (RuleLog.IsOn())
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

        if (RuleLog.IsOn())
        {
            RuleLog.Every("ChatLines.NewestAt", RuleLog.StatusSeconds, $"ChatLines.NewestAt: returns {newest:0.0} s");
        }
        return newest;
    }

    private static string Line(ChatMessage message, bool withPlatform, Func<string, string> withEmotes)
    {
        string line = message.Text; // a line of the game chat is formatted by the game already
        if (message.Platform != ChatPlatform.Game)
        {
            string platform = withPlatform ? $"[{message.Platform}] " : "";
            string colour = NameColour.Of(message.Colour, message.Author);
            string said = TextCleaner.Clean(message.Text);
            line = $"{platform}<color={colour}>{TextCleaner.Clean(message.Author)}</color>: " +
                   (withEmotes == null ? said : withEmotes(said));
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("ChatLines.Line", RuleLog.StatusSeconds,
                $"ChatLines.Line: platform={message.Platform}, length={line.Length}");
        }
        return line;
    }
}
