// NewestMessages.cs - picks the messages that can be seen in the chat box.

using System.Collections.Generic;
using System.Linq;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Picks the messages that can be seen in the chat box. A message takes at least one row, so more messages than
///     rows are never seen; writing them anyway made most of the memory the mod left behind (lab run of 2026-12-25).
/// </summary>
internal static class NewestMessages
{
    /// The newest messages, oldest first, at most <c>most</c>; the game's own lines only when <c>withGameLines</c> is
    /// set.
    internal static IReadOnlyList<ChatMessage> Take(IReadOnlyList<ChatMessage> messages, bool withGameLines, int most)
    {
        var newest = new List<ChatMessage>();
        for (int i = messages.Count - 1; i >= 0 && newest.Count < most; i--)
        {
            if (withGameLines || messages[i].Platform != ChatPlatform.Game)
            {
                newest.Add(messages[i]);
            }
        }

        newest.Reverse();
        if (RuleLog.Due("NewestMessages.Take", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NewestMessages.Take", RuleLog.StatusSeconds,
                $"NewestMessages.Take: {newest.Count} of {messages.Count}, at most {most}");
        }

        return newest;
    }

    /// How many of the messages of the streams were not taken: all of them are older than the ones that were.
    internal static int LeftOut(IReadOnlyList<ChatMessage> messages, IReadOnlyList<ChatMessage> taken)
    {
        int left = messages.Count(m => m.Platform != ChatPlatform.Game) -
                   taken.Count(m => m.Platform != ChatPlatform.Game);
        if (RuleLog.Due("NewestMessages.LeftOut", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NewestMessages.LeftOut", RuleLog.StatusSeconds, $"NewestMessages.LeftOut: returns {left}");
        }

        return left;
    }
}
