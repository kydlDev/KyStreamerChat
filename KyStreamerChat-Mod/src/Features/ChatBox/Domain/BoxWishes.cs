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

    /// The height of the rows the player wants to see; 0 = HeightPercent decides.
    internal float RowsHeight { get; set; }

    /// The height of the newest message: the box grows when it does not fit, a message is always shown whole.
    internal float LeastHeight { get; set; }

    internal int MoveRight { get; set; }
    internal int MoveUp { get; set; }
}
