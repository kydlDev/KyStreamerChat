// YouTubeChannel.cs - reads the YouTube channel the player typed and gives the addresses YouTube is asked at.

using System;
using System.Linq;

namespace KyStreamerChat.Features.YouTube.Domain;

/// <summary>
///     Reads the YouTube channel the player typed: <c>@name</c>, <c>name</c>, the channel's id (<c>UC...</c>) or a
///     pasted address. Gives the addresses YouTube is asked at; none of them needs a login.
/// </summary>
internal static class YouTubeChannel
{
    internal const int MostCharacters = 60;
    internal const string ChatFeed = "https://www.youtube.com/youtubei/v1/live_chat/get_live_chat?prettyPrint=false";
    private const string Site = "youtube.com/";
    private const string IdFolder = "channel/";
    private const string IdStart = "UC";
    private const int IdLength = 24;

    /// <c>@name</c> or <c>UC...</c>; empty when the text cannot be a channel.
    internal static string Name(string typed)
    {
        string name = (typed ?? "").Trim();
        int site = name.IndexOf(Site, StringComparison.OrdinalIgnoreCase);
        name = site < 0 ? name : name.Substring(site + Site.Length);
        name = name.StartsWith(IdFolder, StringComparison.OrdinalIgnoreCase) ? name.Substring(IdFolder.Length) : name;
        name = name.TrimStart('@').Split('/', '?')[0];
        bool valid = name.Length > 0 && name.Length <= MostCharacters && name.All(IsAllowed);
        name = IsId(name) ? name : "@" + name;
        RuleLog.Verbose($"YouTubeChannel.Name: typed={typed}, name={name}, valid={valid}");
        return valid ? name : "";
    }

    /// The page that shows the live stream of the channel, if there is one.
    internal static string LiveAddress(string name)
    {
        string folder = IsId(name) ? IdFolder + name : "@" + Uri.EscapeDataString(name.TrimStart('@'));
        string address = $"https://www.youtube.com/{folder}/live";
        RuleLog.Verbose($"YouTubeChannel.LiveAddress: returns {address}");
        return address;
    }

    internal static string ChatAddress(string video)
    {
        string address = $"https://www.youtube.com/live_chat?v={video}&is_popout=1";
        RuleLog.Verbose($"YouTubeChannel.ChatAddress: returns {address}");
        return address;
    }

    /// What is sent to the chat feed: which page of the chat comes next.
    internal static string Question(string token, string version)
    {
        string question = $"{{\"context\":{{\"client\":{{\"clientName\":\"WEB\",\"clientVersion\":\"{version}" +
                          $"\"}}}},\"continuation\":\"{token}\"}}";
        RuleLog.Verbose($"YouTubeChannel.Question: length={question.Length}, version={version}");
        return question;
    }

    private static bool IsId(string name)
    {
        bool id = name.Length == IdLength && name.StartsWith(IdStart, StringComparison.Ordinal);
        RuleLog.Verbose($"YouTubeChannel.IsId: {name} is {id}");
        return id;
    }

    private static bool IsAllowed(char c)
    {
        bool allowed = char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-';
        if (RuleLog.Due("YouTubeChannel.IsAllowed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("YouTubeChannel.IsAllowed", RuleLog.DetailSeconds, $"YouTubeChannel.IsAllowed: '{c}' " +
                                                                             $"{allowed}");
        }

        return allowed;
    }
}
