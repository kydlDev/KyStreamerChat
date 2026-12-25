// HiddenNames.cs - whose messages are not shown: chat bots, and the names the player typed.

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Whose messages are not shown: chat bots, and the names the player typed (user, 2026-12-25). Twitch and Kick mark
///     most bots with a badge; YouTube marks none, so the well-known ones are also found by their name. A bot of the
///     channel itself is a moderator with a name such as SchnozeBot; a viewer called Abbot is not.
/// </summary>
internal static class HiddenNames
{
    private const string BotEnding = "bot";
    private static readonly char[] Between = { ',', ';' };

    // only letters and digits, see Plain: "Sery_Bot" and "@SeryBot" are the same name
    private static readonly HashSet<string> Bots = new()
    {
        "nightbot", "streamelements", "streamlabs", "moobot", "fossabot", "wizebot", "soundalerts", "serybot",
        "kofistreambot", "restreambot", "phantombot", "botrix", "kickbot", "kicklet", "tangiabot", "songlistbot",
        "pokemoncommunitygame", "streamstickers"
    };

    /// <c>typed</c>: the names the player does not want to see, separated by commas.
    internal static bool Hides(ChatMessage message, bool hideBots, string typed)
    {
        string name = Plain(message.Author);
        bool ownBot = message.IsModerator && name.EndsWith(BotEnding, StringComparison.Ordinal);
        bool bot = hideBots && (message.IsBot || ownBot || Bots.Contains(name));
        bool unwanted = name.Length > 0 && typed.Split(Between).Any(t => Plain(t) == name);
        if (RuleLog.Due("HiddenNames.Hides", RuleLog.StatusSeconds))
        {
            RuleLog.Every("HiddenNames.Hides", RuleLog.StatusSeconds,
                $"HiddenNames.Hides: '{name}', bot={bot}, unwanted={unwanted}");
        }

        return message.Support == SupportKind.None && (bot || unwanted); // a gift or a donation is always shown
    }

    private static string Plain(string name)
    {
        string plain = new(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        if (RuleLog.Due("HiddenNames.Plain", RuleLog.StatusSeconds))
        {
            RuleLog.Every("HiddenNames.Plain", RuleLog.StatusSeconds, $"HiddenNames.Plain: '{name}' is '{plain}'");
        }

        return plain;
    }
}
