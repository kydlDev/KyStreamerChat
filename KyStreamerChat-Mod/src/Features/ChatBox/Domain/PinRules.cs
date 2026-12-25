// PinRules.cs - which gifts and donations are pinned above the chat box.

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Which gifts and donations are pinned above the chat box: the ones that a busy chat pushed out of it, for a
///     while, so the streamer can thank everybody (user, 2026-12-25). What is still in the box is not shown twice.
/// </summary>
internal static class PinRules
{
    internal const int Most = 5;

    /// <c>hidden</c>: how many of the oldest messages of the streams are above the upper edge of the box.
    internal static IReadOnlyList<ChatMessage> Choose(ChatLog log, int hidden, double now, double seconds)
    {
        IReadOnlyList<ChatMessage> pins = Array.Empty<ChatMessage>();
        if (log.Support.Any(m => IsPinned(m, now, seconds)))
        {
            var seen = new HashSet<ChatMessage>(log.Messages.Where(m => m.Platform != ChatPlatform.Game).Skip(hidden));
            List<ChatMessage> gone = log.Support.Where(m => IsPinned(m, now, seconds) && !seen.Contains(m)).ToList();
            pins = gone.Skip(gone.Count - Most).ToList();
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("PinRules.Choose", RuleLog.DetailSeconds, $"PinRules.Choose: hidden={hidden}, " +
                $"pins={pins.Count}");
        }

        return pins;
    }

    // a subscription for oneself is not pinned: in a big chat there are too many of them
    private static bool IsPinned(ChatMessage message, double now, double seconds)
    {
        bool pinned = message.Support != SupportKind.None && message.Support != SupportKind.Subscribed &&
                      now - message.At < seconds;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PinRules.IsPinned", RuleLog.DetailSeconds,
                $"PinRules.IsPinned: {message.Support}, age={now - message.At:0}, returns {pinned}");
        }

        return pinned;
    }
}
