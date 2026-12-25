// TwitchEmotes.cs - finds Twitch's own emotes in a message.

using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>
///     Finds Twitch's own emotes in a message. Twitch sends where each one stands, counted in whole characters:
///     <c>25:0-4,12-16/1902:6-10</c> is emote 25 at two places and emote 1902 at one.
/// </summary>
internal static class TwitchEmotes
{
    /// Adds the word and the picture's address of every emote to <c>emotes</c>. Returns how many there are now.
    internal static int Find(string places, string text, Dictionary<string, string> emotes)
    {
        foreach (string one in places.Split('/'))
        {
            string[] parts = one.Split(':', ',');
            string word = parts.Length > 1 ? Word(parts[1], text) : "";
            if (word.Length > 0)
            {
                emotes[word] = $"https://static-cdn.jtvnw.net/emoticons/v2/{parts[0]}/default/dark/2.0";
            }
        }

        if (RuleLog.Due("TwitchEmotes.Find", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEmotes.Find", RuleLog.StatusSeconds, $"TwitchEmotes.Find: '{places}', {emotes.Count}");
        }

        return emotes.Count;
    }

    // "0-4": an emoji before it is one character for Twitch, but two for C#
    private static string Word(string place, string text)
    {
        string[] ends = place.Split('-');
        var word = new StringBuilder();
        int first = Number(ends[0]);
        int last = first < 0 ? first : Number(ends[ends.Length - 1]); // nothing is taken from a place without numbers
        for (int i = 0, at = 0; i < text.Length && at <= last; at++)
        {
            int length = char.IsSurrogatePair(text, i) ? 2 : 1;
            word.Append(at >= first ? text.Substring(i, length) : "");
            i += length;
        }

        if (RuleLog.Due("TwitchEmotes.Word", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEmotes.Word", RuleLog.StatusSeconds, $"TwitchEmotes.Word: {place} is '{word}'");
        }

        return word.ToString();
    }

    // -1 when it is no number
    private static int Number(string digits)
    {
        bool isNumber = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int number);
        if (RuleLog.Due("TwitchEmotes.Number", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEmotes.Number", RuleLog.StatusSeconds, $"TwitchEmotes.Number: '{digits}', {isNumber}");
        }

        return isNumber ? number : -1;
    }
}
