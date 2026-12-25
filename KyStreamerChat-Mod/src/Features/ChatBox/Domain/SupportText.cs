// SupportText.cs - which text says what a viewer did for the streamer.

using System.Collections.Generic;
using System.Globalization;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>Which text says what a viewer did for the streamer, such as "gifted 5 subscriptions".</summary>
internal static class SupportText
{
    private const string Start = "kystreamerchat_support_";

    // for one, and for several
    private static readonly Dictionary<SupportKind, (string One, string Several)> Texts = new()
    {
        { SupportKind.Subscribed, ("subscribed", "subscribed_months") }, { SupportKind.Gifted, ("gifted", "gifteds") },
        { SupportKind.Money, ("money", "money") }, { SupportKind.Bits, ("bits", "bits") },
        { SupportKind.Kicks, ("kicks", "kicks") }, { SupportKind.Item, ("item", "item") },
        { SupportKind.Raid, ("raid", "raid_viewers") }
    };

    // YouTube has members, not subscriptions
    private static readonly Dictionary<SupportKind, (string One, string Several)> YouTubeTexts = new()
    {
        { SupportKind.Subscribed, ("member", "member_months") },
        { SupportKind.Gifted, ("gifted_member", "gifted_members") }
    };

    /// The key of the text; empty for an ordinary message. Put Value in the place of {0}, the platform in that of {1}.
    internal static string Key(ChatMessage message)
    {
        bool own = message.Platform == ChatPlatform.YouTube && YouTubeTexts.ContainsKey(message.Support);
        Dictionary<SupportKind, (string One, string Several)> texts = own ? YouTubeTexts : Texts;
        bool known = texts.TryGetValue(message.Support, out (string One, string Several) key);
        string name = message.SupportCount > 1 ? key.Several : key.One;
        string full = known ? Start + name : "";
        if (RuleLog.Due("SupportText.Key", RuleLog.StatusSeconds))
        {
            RuleLog.Every("SupportText.Key", RuleLog.StatusSeconds, $"SupportText.Key: {message.Support}, '{full}'");
        }

        return full;
    }

    /// What stands in the place of {0}: the amount, or else the count.
    internal static string Value(ChatMessage message)
    {
        string count = message.SupportCount.ToString("N0", CultureInfo.InvariantCulture);
        string value = message.SupportAmount.Length > 0 ? TextCleaner.Clean(message.SupportAmount) : count;
        if (RuleLog.Due("SupportText.Value", RuleLog.StatusSeconds))
        {
            RuleLog.Every("SupportText.Value", RuleLog.StatusSeconds, $"SupportText.Value: returns '{value}'");
        }

        return value;
    }
}
