// LayoutPlan.cs - what is on the screen right now: the stream chat, the game chat, or both.

using System;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>What LayoutRules decided for this moment.</summary>
internal readonly struct LayoutPlan : IEquatable<LayoutPlan>
{
    internal LayoutPlan(bool showStream, bool hideGameChat, bool aboveGameChat, bool withGameLines)
    {
        (ShowStream, HideGameChat, AboveGameChat, WithGameLines) =
            (showStream, hideGameChat, aboveGameChat, withGameLines);
        if (RuleLog.Due("LayoutPlan", RuleLog.DetailSeconds))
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
    public bool Equals(LayoutPlan other)
    {
        bool same = (ShowStream, HideGameChat, AboveGameChat, WithGameLines).Equals((other.ShowStream,
            other.HideGameChat, other.AboveGameChat, other.WithGameLines));
        RuleLog.Verbose($"LayoutPlan.Equals: returns {same}");
        return same;
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        bool same = obj is LayoutPlan other && Equals(other);
        RuleLog.Verbose($"LayoutPlan.Equals: {obj}, returns {same}");
        return same;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        int hash = (ShowStream, HideGameChat, AboveGameChat, WithGameLines).GetHashCode();
        RuleLog.Verbose($"LayoutPlan.GetHashCode: returns {hash}");
        return hash;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return RuleLog.Decision("LayoutPlan.ToString",
            $"stream={ShowStream}, gameHidden={HideGameChat}, above={AboveGameChat}, gameLines={WithGameLines}");
    }
}
