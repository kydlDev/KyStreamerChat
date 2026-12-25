// PinRules.cs - which gifts, donations and raids are pinned above the chat box.

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Which gifts, donations and raids are pinned above the chat box: the ones that a busy chat pushed out of it, for
///     a while, so the streamer can thank everybody (user, 2026-12-25). What is still in the box is not shown twice.
/// </summary>
internal static class PinRules
{
    internal const int Most = 5;

    /// <c>raids</c>: the raids, or else the gifts and donations; each has a time and places of its own. <c>hidden</c>:
    /// how many of the oldest messages of the streams are above the upper edge of the box.
    internal static IReadOnlyList<ChatMessage> Choose(ChatLog log, bool raids, int hidden, double now, double seconds)
    {
        IReadOnlyList<ChatMessage> pins = Array.Empty<ChatMessage>();
        if (log.Support.Any(m => IsPinned(m, raids, now, seconds)))
        {
            var seen = new HashSet<ChatMessage>(log.Messages.Where(m => m.Platform != ChatPlatform.Game).Skip(hidden));
            var gone = log.Support.Where(m => IsPinned(m, raids, now, seconds) && !seen.Contains(m))
                .ToList();
            pins = gone.Skip(gone.Count - Most).ToList();
        }

        if (RuleLog.Due("PinRules.Choose", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PinRules.Choose", RuleLog.DetailSeconds, $"PinRules.Choose: raids={raids}, " +
                                                                    $"hidden={hidden}, pins={pins.Count}");
        }

        return pins;
    }

    private static bool IsPinned(ChatMessage message, bool raids, double now, double seconds)
    {
        bool pinned = message.Support == SupportKind.Raid == raids && now - message.At < seconds;
        if (RuleLog.Due("PinRules.IsPinned", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PinRules.IsPinned", RuleLog.DetailSeconds,
                $"PinRules.IsPinned: {message.Support}, age={now - message.At:0}, returns {pinned}");
        }

        return pinned;
    }
}
