// YouTubeSupport.cs - finds memberships, gifts and donations in a YouTube live chat.

using System.Globalization;
using System.Linq;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.YouTube.Domain;

/// <summary>
///     Finds memberships, gifts and donations in a YouTube live chat. YouTube also sends a line for everybody who got a
///     gifted membership; those are not shown, only how many were given (user, 2026-12-25).
/// </summary>
internal static class YouTubeSupport
{
    private const string Text = "liveChatTextMessageRenderer";
    private const string Paid = "liveChatPaidMessageRenderer";
    private const string Sticker = "liveChatPaidStickerRenderer";
    private const string Member = "liveChatMembershipItemRenderer";
    private const string Gifts = "liveChatSponsorshipsGiftPurchaseAnnouncementRenderer";
    private const string Item = "giftMessageViewModel";
    private static readonly string[] Shown = { Text, Paid, Sticker, Member, Gifts, Item };

    /// The part of an item that has the message; nothing when it is not for the box.
    internal static JsonValue Body(JsonValue item)
    {
        string kind = Shown.FirstOrDefault(k => item[k].Members != null) ?? "";
        if (RuleLog.Due("YouTubeSupport.Body", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeSupport.Body", RuleLog.StatusSeconds, $"YouTubeSupport.Body: '{kind}'");
        }

        return item[kind];
    }

    /// Where the name and the badges of the author stand.
    internal static JsonValue Author(JsonValue body)
    {
        JsonValue header = body["header"]["liveChatSponsorshipsHeaderRenderer"];
        if (RuleLog.Due("YouTubeSupport.Author", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeSupport.Author", RuleLog.StatusSeconds,
                $"YouTubeSupport.Author: in the header={header.Members != null}");
        }

        return header.Members == null ? body : header;
    }

    /// Writes into the message what the item tells. Returns what it was.
    internal static SupportKind Fill(JsonValue item, ChatMessage message)
    {
        JsonValue body = Body(item);
        message.SupportAmount = body["purchaseAmountText"]["simpleText"].Text;
        if (message.SupportAmount.Length > 0)
        {
            message.Support = SupportKind.Money;
        }
        else if (item[Member].Members != null)
        {
            message.Support = SupportKind.Subscribed;
            message.SupportCount = Number(body["headerPrimaryText"]);
            message.IsSubscriber = true;
        }
        else if (item[Gifts].Members != null)
        {
            message.Support = SupportKind.Gifted;
            message.SupportCount = Number(Author(body)["primaryText"]);
        }
        else if (item[Item].Members != null)
        {
            message.Support = SupportKind.Item;
            message.SupportAmount = body["text"]["content"].Text;
        }
        else
        {
            message.Support = SupportKind.None;
        }

        if (RuleLog.Due("YouTubeSupport.Fill", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeSupport.Fill", RuleLog.StatusSeconds,
                $"YouTubeSupport.Fill: {message.Support} {message.SupportCount} {message.SupportAmount}");
        }

        return message.Support;
    }

    /// Another channel sends its viewers over when its stream ends; null when the banner says something else.
    internal static ChatMessage Raid(JsonValue banner)
    {
        JsonValue raid = banner["contents"]["liveChatBannerRedirectRenderer"];

        // "@Name", " and their viewers just joined." - when this channel sends its own viewers away, the name comes
        // last
        string name = (raid["bannerMessage"]["runs"].Items.FirstOrDefault() ?? JsonValue.None)["text"].Text.Trim();
        bool comes = name.Length > 1 && name[0] == '@';
        if (RuleLog.Due("YouTubeSupport.Raid", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeSupport.Raid", RuleLog.StatusSeconds, $"YouTubeSupport.Raid: '{name}', " +
                                                                        $"comes={comes}");
        }

        return comes
            ? new ChatMessage
            {
                Platform = ChatPlatform.YouTube,
                Id = "raid " + banner["actionId"].Text + name,
                Author = name.TrimStart('@'),
                Support = SupportKind.Raid
            }
            : null;
    }

    // "Sent ", "20", " ", "Channel", " gift memberships": the number is a part of its own in every language
    private static int Number(JsonValue text)
    {
        int number = 0;
        bool found = text["runs"].Items.Any(r =>
            int.TryParse(r["text"].Text, NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out number));
        RuleLog.Verbose($"YouTubeSupport.Number: found={found}, returns {(found ? number : 0)}");
        return found ? number : 0;
    }
}
