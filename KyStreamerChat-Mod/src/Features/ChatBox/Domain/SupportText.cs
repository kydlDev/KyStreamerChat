// SupportText.cs - which text says what a viewer did for the streamer.

using System.Globalization;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>Which text says what a viewer did for the streamer, such as "gifted 5 subscriptions".</summary>
internal static class SupportText
{
    private const string Start = "kystreamerchat_support_";

    /// The key of the text; empty for an ordinary message. Put Value in the place of {0}, the platform in that of {1}.
    internal static string Key(ChatMessage message)
    {
        bool member = message.Platform == ChatPlatform.YouTube, several = message.SupportCount > 1;
        string subscribed = (member ? "member" : "subscribed") + (several ? "_months" : "");
        string gifted = (member ? "gifted_member" : "gifted") + (several ? "s" : "");
        string key = message.Support switch
        {
            SupportKind.Subscribed => subscribed,
            SupportKind.Gifted => gifted,
            SupportKind.Money => "money",
            SupportKind.Bits => "bits",
            SupportKind.Kicks => "kicks",
            SupportKind.Item => "item",
            SupportKind.Raid => several ? "raid_viewers" : "raid",
            _ => ""
        };
        string full = key.Length > 0 ? Start + key : "";
        if (RuleLog.IsOn())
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
        if (RuleLog.IsOn())
        {
            RuleLog.Every("SupportText.Value", RuleLog.StatusSeconds, $"SupportText.Value: returns '{value}'");
        }

        return value;
    }
}
