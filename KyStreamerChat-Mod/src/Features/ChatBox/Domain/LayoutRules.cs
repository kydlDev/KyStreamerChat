// LayoutRules.cs - decides which chat is on the screen (stream chat, game chat or both).

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Decides which chat is on the screen. Whatever the player chose, the game chat is there while the player types:
///     opening the game's chat only ever opens the game chat.
/// </summary>
internal static class LayoutRules
{
    /// <c>gameChatOpen</c>: the game shows its chat window right now; <c>typing</c>: its input line has the keyboard.
    internal static LayoutPlan Plan(ChatLayout layout, ChatView view, bool gameChatOpen, bool typing)
    {
        LayoutPlan plan;
        if (layout == ChatLayout.InPlaceOfGameChat)
        {
            plan = new LayoutPlan(!gameChatOpen && !typing, false, false, false);
        }
        else if (layout == ChatLayout.AboveGameChat)
        {
            plan = new LayoutPlan(true, false, true, false);
        }
        else
        {
            plan = PlanTabs(view, typing);
        }

        if (RuleLog.Due("LayoutRules.Plan", RuleLog.HotSeconds))
        {
            RuleLog.Every("LayoutRules.Plan", RuleLog.HotSeconds,
                $"LayoutRules.Plan: {plan} - layout={layout}, view={view}, gameOpen={gameChatOpen}, typing={typing}");
        }

        return plan;
    }

    private static LayoutPlan PlanTabs(ChatView view, bool typing)
    {
        bool stream = view != ChatView.GameChatOnly && !typing;
        LayoutPlan plan = new(stream, stream, false, view == ChatView.AllChats);
        if (RuleLog.Due("LayoutRules.PlanTabs", RuleLog.HotSeconds))
        {
            RuleLog.Every("LayoutRules.PlanTabs", RuleLog.HotSeconds, $"LayoutRules.PlanTabs: {plan}");
        }

        return plan;
    }
}
