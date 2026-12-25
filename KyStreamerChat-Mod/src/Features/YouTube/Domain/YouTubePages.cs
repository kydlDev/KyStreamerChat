// YouTubePages.cs - finds in YouTube's pages what is needed to follow a live chat.

using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using KyStreamerChat.Core.Json;

namespace KyStreamerChat.Features.YouTube.Domain;

/// <summary>
///     Finds in YouTube's pages what is needed to follow a live chat. The pages are up to two megabytes long: call it
///     on a background task.
/// </summary>
internal static class YouTubePages
{
    private const string Data = "ytInitialData";

    private static readonly Regex Video =
        new("<link rel=\"canonical\" " +
            "href=\"https://www\\.youtube\\.com/watch\\?v=([\\w-]{11})\"", RegexOptions.CultureInvariant);

    private static readonly Regex Channel = new("\"channelId\":\"(UC[\\w-]{22})\"", RegexOptions.CultureInvariant);

    private static readonly Regex Version =
        new("\"INNERTUBE_CLIENT_VERSION\":\"([\\w.]{1,40})\"", RegexOptions.CultureInvariant);

    /// The page of a channel's live stream. No video in the answer = the channel is not live.
    internal static YouTubeAnswer Live(byte[] page)
    {
        string text = Encoding.UTF8.GetString(page);
        var answer = new YouTubeAnswer { Video = First(Video, text), ChannelId = First(Channel, text) };
        var handle = new Regex($"\"browseId\":\"{answer.ChannelId}\",\"canonicalBaseUrl\":\"/(@[^\"/]{{1,60}})\"",
            RegexOptions.CultureInvariant);
        answer.Handle = First(handle, text);
        RuleLog.Verbose($"YouTubePages.Live: length={text.Length}, video={answer.Video}, channel={answer.ChannelId}");
        return answer;
    }

    /// The page of a chat: where all messages can be read ("Live chat", not only "Top chat").
    internal static YouTubeAnswer Chat(byte[] page)
    {
        string text = Encoding.UTF8.GetString(page);
        int data = text.IndexOf(Data, StringComparison.Ordinal);
        int start = data < 0 ? -1 : text.IndexOf('{', data);
        JsonValue chat = start < 0 ? JsonValue.None : JsonReader.ReadPart(text, start)["contents"]["liveChatRenderer"];
        JsonValue choices = chat["header"]["liveChatHeaderRenderer"]["viewSelector"]["sortFilterSubMenuRenderer"];
        string all = (choices["subMenuItems"].Items.LastOrDefault() ?? JsonValue.None)["continuation"]
            ["reloadContinuationData"]["continuation"].Text;
        var answer = new YouTubeAnswer
        {
            Version = First(Version, text),
            Token = all.Length > 0 ? all : YouTubeChat.Next(chat).Token
        };
        RuleLog.Verbose($"YouTubePages.Chat: length={text.Length}, version={answer.Version}, all " +
                        $"messages={all.Length > 0}");
        return answer;
    }

    private static string First(Regex what, string text)
    {
        string found = what.Match(text).Groups[1].Value;
        RuleLog.Verbose($"YouTubePages.First: returns '{found}'");
        return found;
    }
}
