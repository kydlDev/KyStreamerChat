// BoxWishes.cs - the size and place of the chat box the player chose in the F6 menu.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>The size and place of the chat box the player chose in the F6 menu.</summary>
internal sealed class BoxWishes
{
    internal const int SameSize = 100;

    /// Percent of the game chat's width.
    internal int WidthPercent { get; set; } = SameSize;

    /// Percent of the game chat's height.
    internal int HeightPercent { get; set; } = SameSize;

    internal int MoveRight { get; set; }
    internal int MoveUp { get; set; }
}
