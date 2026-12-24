// LayoutPlan.cs - what is on the screen right now: the stream chat, the game chat, or both.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>What LayoutRules decided for this moment.</summary>
internal readonly struct LayoutPlan
{
    internal LayoutPlan(bool showStream, bool hideGameChat, bool aboveGameChat, bool withGameLines)
    {
        (ShowStream, HideGameChat, AboveGameChat, WithGameLines) =
            (showStream, hideGameChat, aboveGameChat, withGameLines);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LayoutPlan", RuleLog.DetailSeconds,
                $"LayoutPlan: showStream={showStream}, hideGameChat={hideGameChat}");
        }
    }

    /// The chat box of this mod is shown.
    internal bool ShowStream { get; }

    /// The game's own chat window is kept closed.
    internal bool HideGameChat { get; }

    /// The chat box sits above the game chat instead of in its place.
    internal bool AboveGameChat { get; }

    /// The lines of the game chat are shown in the chat box too.
    internal bool WithGameLines { get; }

    /// <inheritdoc />
    public override string ToString()
    {
        return RuleLog.Decision("LayoutPlan.ToString",
            $"stream={ShowStream}, gameHidden={HideGameChat}, above={AboveGameChat}, gameLines={WithGameLines}");
    }
}
