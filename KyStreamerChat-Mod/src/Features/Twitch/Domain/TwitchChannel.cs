// TwitchChannel.cs - reads the channel name the player typed.

using System;
using System.Linq;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>
///     Reads the channel name the player typed: <c>Name</c>, <c>#name</c>, <c>@name</c> and a pasted address such as
///     <c>https://www.twitch.tv/name</c> all mean the same channel.
/// </summary>
internal static class TwitchChannel
{
    internal const int MostCharacters = 25;
    private const string Site = "twitch.tv/";

    /// The channel's login name; empty when the text cannot be one.
    internal static string Name(string typed)
    {
        string name = (typed ?? "").Trim().ToLowerInvariant();
        int site = name.IndexOf(Site, StringComparison.Ordinal);
        name = site < 0 ? name : name.Substring(site + Site.Length);
        name = name.TrimStart('#', '@').Split('/', '?')[0];
        bool valid = name.Length > 0 && name.Length <= MostCharacters && name.All(IsAllowed);
        if (RuleLog.Due("TwitchChannel.Name", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchChannel.Name", RuleLog.StatusSeconds,
                $"TwitchChannel.Name: typed={typed}, name={name}, valid={valid}");
        }

        return valid ? name : "";
    }

    private static bool IsAllowed(char c)
    {
        bool letter = c >= 'a' && c <= 'z', digit = c >= '0' && c <= '9';
        bool allowed = letter || digit || c == '_';
        if (RuleLog.Due("TwitchChannel.IsAllowed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TwitchChannel.IsAllowed", RuleLog.DetailSeconds,
                $"TwitchChannel.IsAllowed: '{c}' returns {allowed}");
        }

        return allowed;
    }
}
