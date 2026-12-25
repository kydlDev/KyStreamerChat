// Mentions.cs - finds the messages that are meant for the streamer.

using System.Text.RegularExpressions;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Finds the messages that are meant for the streamer: they tag the channel, such as <c>@mychannel</c>, or they are
///     an answer to a message of the streamer.
/// </summary>
internal static class Mentions
{
    private const char Tag = '@';

    /// <c>channel</c>: the channel's name on the platform of the message; nothing is meant for an empty one.
    internal static bool IsForStreamer(ChatMessage message, string channel)
    {
        string name = channel.TrimStart(Tag);
        bool tagged = false;
        if (name.Length > 0)
        {
            string either = Regex.Escape(name).Replace("-", "[-_]"); // Kick writes my_name as my-name in its addresses
            tagged = IsMatch(message.Text, $@"{Tag}{either}(?![\w-])") ||
                     IsMatch(message.ReplyTo.TrimStart(Tag), $"^{either}$");
        }

        if (RuleLog.Due("Mentions.IsForStreamer", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Mentions.IsForStreamer", RuleLog.StatusSeconds,
                $"Mentions.IsForStreamer: channel '{name}', returns {tagged}");
        }

        return tagged;
    }

    private static bool IsMatch(string text, string pattern)
    {
        bool found = Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (RuleLog.Due("Mentions.IsMatch", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Mentions.IsMatch", RuleLog.StatusSeconds, $"Mentions.IsMatch: {pattern}, returns {found}");
        }

        return found;
    }
}
