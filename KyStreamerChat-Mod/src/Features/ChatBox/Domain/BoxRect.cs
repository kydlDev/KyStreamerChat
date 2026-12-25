// BoxRect.cs - a rectangle on the screen, in the units of the game's menus.

using System;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>A rectangle on the screen, in the units of the game's menus; x and y are the lower left corner.</summary>
internal readonly struct BoxRect : IEquatable<BoxRect>
{
    internal BoxRect(float x, float y, float width, float height)
    {
        (X, Y, Width, Height) = (x, y, width, height);
        if (RuleLog.Due("BoxRect", RuleLog.DetailSeconds))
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
    public bool Equals(BoxRect other)
    {
        bool same = (X, Y, Width, Height).Equals((other.X, other.Y, other.Width, other.Height));
        RuleLog.Verbose($"BoxRect.Equals: returns {same}");
        return same;
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        bool same = obj is BoxRect other && Equals(other);
        RuleLog.Verbose($"BoxRect.Equals: {obj}, returns {same}");
        return same;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        int hash = (X, Y, Width, Height).GetHashCode();
        RuleLog.Verbose($"BoxRect.GetHashCode: returns {hash}");
        return hash;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return RuleLog.Decision("BoxRect.ToString", $"x={X:0}, y={Y:0}, width={Width:0}, height={Height:0}");
    }
}
