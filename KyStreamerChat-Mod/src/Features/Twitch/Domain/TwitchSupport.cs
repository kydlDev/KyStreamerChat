// TwitchSupport.cs - finds subscriptions, gifts and donations in a line of the Twitch chat.

using System;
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

    // Cheer100: the bits stand in the message a second time
    private static readonly Regex Cheer = new(@"(?<!\S)cheer\d+(?!\S)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// Writes into the message what the line tells. Returns what it was.
    internal static SupportKind Fill(IrcMessage irc, ChatMessage message)
    {
        int bits = Number(irc, "bits");
        bool ofGroup = irc.Tag(Param + "community-gift-id").Length > 0;
        (message.Support, message.SupportCount) = irc.Tag("msg-id") switch
        {
            "sub" or "resub" => (SupportKind.Subscribed, Number(irc, Param + "cumulative-months")),
            "giftpaidupgrade" or "anongiftpaidupgrade" or "primepaidupgrade" => (SupportKind.Subscribed, 1),
            "submysterygift" => (SupportKind.Gifted, Number(irc, Param + "mass-gift-count")),
            "subgift" when !ofGroup => (SupportKind.Gifted, 1),
            "charitydonation" => (SupportKind.Money, 0),
            "raid" => (SupportKind.Raid, Number(irc, Param + "viewerCount")),
            _ => (bits > 0 ? SupportKind.Bits : SupportKind.None, bits)
        };
        message.IsSubscriber |= message.Support == SupportKind.Subscribed;
        message.SupportAmount = message.Support == SupportKind.Money ? Money(irc) : "";
        message.Text = message.Support == SupportKind.Bits ? Cheer.Replace(message.Text, "").Trim() : message.Text;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("TwitchSupport.Fill", RuleLog.StatusSeconds,
                $"TwitchSupport.Fill: {irc.Tag("msg-id")}, returns {message.Support} {message.SupportCount}");
        }

        return message.Support;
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
        if (RuleLog.IsOn())
        {
            RuleLog.Every("TwitchSupport.Number", RuleLog.StatusSeconds,
                $"TwitchSupport.Number: {tag}={number}, is one={isNumber}");
        }

        return number;
    }
}
