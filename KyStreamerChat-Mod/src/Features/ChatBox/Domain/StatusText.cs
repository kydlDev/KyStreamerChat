// StatusText.cs - which text the Status page shows for the chat of a platform.

using System.Collections.Generic;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Which text the Status page shows for the chat of a platform: what works, or what the player can do.
/// </summary>
internal static class StatusText
{
    internal const string NotLive = "the channel is not live";
    internal const string NoChat = "the live stream has no chat, or it is over";
    internal const string NoSuchChannel = "there is no such channel";
    private const string Start = "kystreamerchat_status_";

    private static readonly Dictionary<string, string> Problems = new()
    {
        { NotLive, "not_live" }, { NoChat, "no_chat" }, { NoSuchChannel, "no_such_channel" }
    };

    /// The key of the text. <c>typed</c> is what the player wrote, <c>channel</c> the name the mod found in it.
    internal static string Key(bool on, string typed, string channel, bool open, string problem)
    {
        string key = Problems.TryGetValue(problem, out string known) ? known : "failed";
        if (!on)
        {
            key = "off";
        }
        else if (typed.Trim().Length == 0)
        {
            key = "no_channel";
        }
        else if (channel.Length == 0)
        {
            key = "bad_name";
        }
        else if (open)
        {
            key = "open";
        }
        else if (problem.Length == 0)
        {
            key = "opening";
        }
        else
        {
            RuleLog.Verbose($"StatusText.Key: problem '{problem}'");
        }

        RuleLog.Verbose($"StatusText.Key: on={on}, channel='{channel}', open={open}, returns {key}");
        return Start + key;
    }
}
