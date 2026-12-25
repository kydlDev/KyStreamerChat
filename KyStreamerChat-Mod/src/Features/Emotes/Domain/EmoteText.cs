// EmoteText.cs - leaves room for the emotes in a message and reads which picture belongs where.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Leaves room for the emotes in a message: an emote's word becomes three unseen characters that are together as
///     wide as the picture, inside a link that carries the picture's number. An emote that goes on top of the one
///     before it takes no room; its number joins the same link.
/// </summary>
internal static class EmoteText
{
    private const string Unseen = "000";
    private const char Between = ',';

    /// Room for one icon. Returns nothing when its picture is missing.
    internal static string Icon(EmotePlace place)
    {
        string room = place == null ? "" : Room(new List<int> { place.Number }, place.Height * place.Shape);
        if (RuleLog.Due("EmoteText.Icon", RuleLog.StatusSeconds))
        {
            RuleLog.Every("EmoteText.Icon", RuleLog.StatusSeconds, $"EmoteText.Icon: length={room.Length}");
        }

        return room;
    }

    /// <c>size</c>: the height of an emote, measured in text sizes. <c>find</c>: null = no picture, the word stays.
    /// <c>text</c> is tidy, but not escaped yet: a smiley such as &lt;3 has to be recognised first.
    internal static string Write(string text, float size, Func<string, EmotePlace> find)
    {
        var parts = new List<string>();
        var numbers = new List<int>();
        float shape = 1f;
        foreach (string word in text.Split(' '))
        {
            EmotePlace place = find(word);
            bool joins = place != null && place.OnTop && numbers.Count > 0;
            if (!joins && numbers.Count > 0)
            {
                parts.Add(Room(numbers, size * shape));
                numbers.Clear();
            }

            if (place == null)
            {
                parts.Add(Plain(word, size, find));
            }
            else
            {
                shape = joins ? shape : place.Shape;
                numbers.Add(place.Number);
            }
        }

        if (numbers.Count > 0)
        {
            parts.Add(Room(numbers, size * shape));
        }

        string written = string.Join(" ", parts);
        if (RuleLog.Due("EmoteText.Write", RuleLog.StatusSeconds))
        {
            RuleLog.Every("EmoteText.Write", RuleLog.StatusSeconds,
                $"EmoteText.Write: length {text.Length} -> {written.Length}");
        }

        return written;
    }

    // a word without a picture; emoji stand in it without a space before them ("lol" and two laughing faces)
    private static string Plain(string word, float size, Func<string, EmotePlace> find)
    {
        var written = new StringBuilder();
        int from = 0, at = 0;
        while (at < word.Length)
        {
            int length = Emoji.LengthAt(word, at);
            EmotePlace place = length > 0 ? find(word.Substring(at, length)) : null;
            if (place != null)
            {
                written.Append(TextCleaner.Escape(word.Substring(from, at - from)));
                written.Append(Room(new List<int> { place.Number }, size * place.Shape));
                from = at + length;
            }

            at += Math.Max(1, length);
        }

        written.Append(TextCleaner.Escape(word.Substring(from)));
        if (RuleLog.Due("EmoteText.Plain", RuleLog.StatusSeconds))
        {
            RuleLog.Every("EmoteText.Plain", RuleLog.StatusSeconds,
                $"EmoteText.Plain: length {word.Length} -> {written.Length}");
        }

        return written.ToString();
    }

    /// The numbers a link carries, the lowest picture first. Empty for a link that is not from here.
    internal static int[] Numbers(string link)
    {
        string[] parts = (link ?? "").Split(Between);
        int[] numbers = parts.Where(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
        if (RuleLog.Due("EmoteText.Numbers", RuleLog.StatusSeconds))
        {
            RuleLog.Every("EmoteText.Numbers", RuleLog.StatusSeconds,
                $"EmoteText.Numbers: '{link}' has {numbers.Length}");
        }

        return numbers.Length == parts.Length ? numbers : Array.Empty<int>();
    }

    private static string Room(List<int> numbers, float width)
    {
        string link = string.Join(Between.ToString(), numbers);
        string each = (width / Unseen.Length).ToString("0.###", CultureInfo.InvariantCulture);
        string room = $"<link=\"{link}\"><color=#00000000><mspace={each}em>{Unseen}</mspace></color></link>";
        if (RuleLog.Due("EmoteText.Room", RuleLog.StatusSeconds))
        {
            RuleLog.Every("EmoteText.Room", RuleLog.StatusSeconds, $"EmoteText.Room: {link}, each {each} em");
        }

        return room;
    }
}
