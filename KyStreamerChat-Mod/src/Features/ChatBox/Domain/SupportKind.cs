// SupportKind.cs - what a viewer did for the streamer.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>What a viewer did for the streamer; the count or the amount stands in the message.</summary>
internal enum SupportKind
{
    None,

    /// Subscribed, or became a member on YouTube; the count is the number of months.
    Subscribed,

    /// Paid subscriptions for others; the count says how many.
    Gifted,

    /// Money, the amount as the platform writes it.
    Money,

    /// Twitch's bits.
    Bits,

    /// Kick's paid currency.
    Kicks,

    /// Another streamer sends the own viewers over; the count is how many, 0 when the platform does not tell.
    Raid,

    /// One of YouTube's small gifts; the amount is YouTube's own text, such as "sent Treat".
    Item
}
