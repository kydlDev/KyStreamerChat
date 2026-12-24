// BoxRect.cs - a rectangle on the screen, in the units of the game's menus.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>A rectangle on the screen, in the units of the game's menus; x and y are the lower left corner.</summary>
internal readonly struct BoxRect
{
    internal BoxRect(float x, float y, float width, float height)
    {
        (X, Y, Width, Height) = (x, y, width, height);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BoxRect", RuleLog.DetailSeconds,
                $"BoxRect: {width:0} x {height:0} at {x:0}, {y:0}");
        }
    }

    internal float X { get; }
    internal float Y { get; }
    internal float Width { get; }
    internal float Height { get; }

    /// <inheritdoc />
    public override string ToString()
    {
        return RuleLog.Decision("BoxRect.ToString", $"x={X:0}, y={Y:0}, width={Width:0}, height={Height:0}");
    }
}
