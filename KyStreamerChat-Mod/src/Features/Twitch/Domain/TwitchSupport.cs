// TwitchSupport.cs - finds subscriptions, gifts and donations in a line of the Twitch chat.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>
///     Finds subscriptions, gifts and donations in a line of the Twitch chat. A gift comes as one line with the number
///     of subscriptions, followed by one line for everybody who got one: only the first is shown (user, 2026-12-25).
/// </summary>
internal static class TwitchSupport
{
    private const string Param = "msg-param-";

    // what a notice tells: the kind, and how many or the tag that says how many
    private static readonly Dictionary<string, (SupportKind Kind, int Count, string CountTag)> Notices = new()
    {
        { "sub", (SupportKind.Subscribed, 0, "cumulative-months") },
        { "resub", (SupportKind.Subscribed, 0, "cumulative-months") },
        { "giftpaidupgrade", (SupportKind.Subscribed, 1, "") },
        { "anongiftpaidupgrade", (SupportKind.Subscribed, 1, "") },
        { "primepaidupgrade", (SupportKind.Subscribed, 1, "") },
        { "submysterygift", (SupportKind.Gifted, 0, "mass-gift-count") },
        { "subgift", (SupportKind.Gifted, 1, "") },
        { "charitydonation", (SupportKind.Money, 0, "") },
        { "raid", (SupportKind.Raid, 0, "viewerCount") }
    };

    // Cheer100: the bits stand in the message a second time
    private static readonly Regex Cheer = new(@"(?<!\S)cheer\d+(?!\S)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// Writes into the message what the line tells. Returns what it was.
    internal static SupportKind Fill(IrcMessage irc, ChatMessage message)
    {
        (message.Support, message.SupportCount) = Read(irc);
        message.IsSubscriber |= message.Support == SupportKind.Subscribed;
        message.SupportAmount = message.Support == SupportKind.Money ? Money(irc) : "";
        message.Text = message.Support == SupportKind.Bits ? Cheer.Replace(message.Text, "").Trim() : message.Text;
        if (RuleLog.Due("TwitchSupport.Fill", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchSupport.Fill", RuleLog.StatusSeconds,
                $"TwitchSupport.Fill: {irc.Tag("msg-id")}, returns {message.Support} {message.SupportCount}");
        }

        return message.Support;
    }

    private static (SupportKind Kind, int Count) Read(IrcMessage irc)
    {
        string notice = irc.Tag("msg-id");
        bool ofGroup = notice == "subgift" && irc.Tag(Param + "community-gift-id").Length > 0;
        int bits = Number(irc, "bits");
        (SupportKind Kind, int Count) read = (bits > 0 ? SupportKind.Bits : SupportKind.None, bits);
        if (!ofGroup && Notices.TryGetValue(notice, out (SupportKind Kind, int Count, string CountTag) found))
        {
            read = (found.Kind, found.CountTag.Length > 0 ? Number(irc, Param + found.CountTag) : found.Count);
        }

        if (RuleLog.Due("TwitchSupport.Read", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchSupport.Read", RuleLog.StatusSeconds,
                $"TwitchSupport.Read: '{notice}', of a bigger gift={ofGroup}, returns {read}");
        }

        return read;
    }

    // 1234 with the exponent 2 is 12.34
    private static string Money(IrcMessage irc)
    {
        int digits = Math.Max(0, Math.Min(4, Number(irc, Param + "exponent")));
        double amount = Number(irc, Param + "donation-amount") / Math.Pow(10d, digits);
        string money = amount.ToString("N" + digits, CultureInfo.InvariantCulture) + " " +
                       irc.Tag(Param + "donation-currency");
        RuleLog.Verbose($"TwitchSupport.Money: returns {money}");
        return money.Trim();
    }

    private static int Number(IrcMessage irc, string tag)
    {
        bool isNumber = int.TryParse(irc.Tag(tag), NumberStyles.None, CultureInfo.InvariantCulture, out int number);
        if (RuleLog.Due("TwitchSupport.Number", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchSupport.Number", RuleLog.StatusSeconds,
                $"TwitchSupport.Number: {tag}={number}, is one={isNumber}");
        }

        return number;
    }
}
