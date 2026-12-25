// Emoticons.cs - the smileys people type, such as <3 and :), and Twitch's pictures for them.

using System.Collections.Generic;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     The smileys people type, such as <c>&lt;3</c> and <c>:)</c>. Twitch turns them into pictures itself; the same
///     pictures are used for the chats of YouTube and Kick (user, 2026-12-24).
/// </summary>
internal static class Emoticons
{
    private static readonly Dictionary<string, int> Known = new()
    {
        { ":)", 1 }, { ":-)", 1 }, { ":(", 2 }, { ":-(", 2 }, { ":D", 3 }, { ":-D", 3 }, { ">(", 4 }, { ":|", 5 },
        { ":-|", 5 }, { "O_o", 6 }, { "o_O", 6 }, { "O_O", 6 }, { "o_o", 6 }, { "B)", 7 }, { "B-)", 7 }, { ":O", 8 },
        { ":o", 8 }, { ":-O", 8 }, { "<3", 9 }, { ":/", 10 }, { ":-/", 10 }, { ";)", 11 }, { ";-)", 11 }, { ":P", 12 },
        { ":p", 12 }, { ":-P", 12 }, { ";P", 13 }, { ";p", 13 }, { "R)", 14 }
    };

    /// The address of the picture; empty for a word that is no smiley.
    internal static string Address(string word)
    {
        string address = Known.TryGetValue(word, out int number)
            ? $"https://static-cdn.jtvnw.net/emoticons/v2/{number}/default/dark/2.0"
            : "";
        if (RuleLog.Due("Emoticons.Address", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Emoticons.Address", RuleLog.StatusSeconds, $"Emoticons.Address: '{word}' is '{address}'");
        }

        return address;
    }
}
