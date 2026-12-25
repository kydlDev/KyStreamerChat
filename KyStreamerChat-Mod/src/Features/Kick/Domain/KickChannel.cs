// KickChannel.cs - reads the Kick channel name the player typed and gives the addresses Kick is asked at.

using System;
using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Json;

namespace KyStreamerChat.Features.Kick.Domain;

/// <summary>
///     Reads the Kick channel name the player typed (also a pasted <c>https://kick.com/name</c>) and gives the
///     addresses Kick is asked at. None of them needs a login.
/// </summary>
internal static class KickChannel
{
    internal const int MostCharacters = 50;

    /// Kick tells here where its chat is right now; that changes, so it is asked before every connection.
    internal const string ConnectionAddress = "https://web.kick.com/api/v1/realtime/connection";

    private const string Site = "kick.com/";

    /// The channel's name in Kick's addresses; empty when the text cannot be one.
    internal static string Name(string typed)
    {
        string name = (typed ?? "").Trim().ToLowerInvariant();
        int site = name.IndexOf(Site, StringComparison.Ordinal);
        name = site < 0 ? name : name.Substring(site + Site.Length);
        name = name.TrimStart('#', '@').Split('/', '?')[0].Replace('_', '-');
        bool valid = name.Length > 0 && name.Length <= MostCharacters && name.All(IsAllowed);
        RuleLog.Verbose($"KickChannel.Name: typed={typed}, name={name}, valid={valid}");
        return valid ? name : "";
    }

    internal static string InfoAddress(string name)
    {
        string address = "https://kick.com/api/v2/channels/" + name;
        RuleLog.Verbose($"KickChannel.InfoAddress: returns {address}");
        return address;
    }

    /// What Kick wants to know before it tells where the chat is: a random number, and which kind of line we can use.
    internal static string ConnectionQuestion(Guid visitor)
    {
        string question = $"{{\"client\":{{\"id\":\"{visitor}\",\"type\":\"web\"}}," +
                          "\"capabilities\":{\"accepted_providers\":[{\"provider\":\"pusher\"}]}}";
        RuleLog.Verbose($"KickChannel.ConnectionQuestion: length={question.Length}");
        return question;
    }

    /// The address of the open line in Kick's answer; empty when the answer has none we can use.
    internal static string LineAddress(JsonValue answer)
    {
        JsonValue line = answer["data"]["connections"].Items.FirstOrDefault(c => c["provider"].Text == "pusher") ??
                         JsonValue.None;
        string key = line["credentials"]["app_key"].Text, cluster = line["credentials"]["cluster"].Text;
        bool usable = key.Length > 0 && key.All(char.IsLetterOrDigit) && cluster.Length > 0 && cluster.All(IsAllowed);
        RuleLog.Verbose($"KickChannel.LineAddress: usable={usable}, cluster={cluster}");
        return usable ? $"wss://ws-{cluster}.pusher.com/app/{key}?protocol=7&client=js&version=8.4.0&flash=false" : "";
    }

    /// What the mod listens to: the messages and subscriptions, the gifted subscriptions, and the paid Kicks.
    internal static IReadOnlyList<string> Topics(string chatRoom, string channelId)
    {
        string[] topics = { $"chatrooms.{chatRoom}.v2", $"chatroom_{chatRoom}", $"channel_{channelId}" };
        RuleLog.Verbose($"KickChannel.Topics: returns {topics.Length}, chat room {chatRoom}, channel {channelId}");
        return topics;
    }

    /// The message that asks for one of the topics.
    internal static string Subscribe(string topic)
    {
        string message = "{\"event\":\"pusher:subscribe\",\"data\":{\"auth\":\"\",\"channel\":\"" + topic + "\"}}";
        RuleLog.Verbose($"KickChannel.Subscribe: returns {message}");
        return message;
    }

    private static bool IsAllowed(char c)
    {
        bool letter = c >= 'a' && c <= 'z', digit = c >= '0' && c <= '9';
        bool allowed = letter || digit || c == '-';
        if (RuleLog.Due("KickChannel.IsAllowed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KickChannel.IsAllowed", RuleLog.DetailSeconds, $"KickChannel.IsAllowed: '{c}' is {allowed}");
        }

        return allowed;
    }
}
