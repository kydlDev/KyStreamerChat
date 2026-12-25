// BoxRules.cs - where the chat box sits and how big it is.

using System;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     Where the chat box sits: measured from the game's own chat window, so it fits every screen and every GUI scale,
///     then moved and sized as the player wishes. It never leaves the screen.
/// </summary>
internal static class BoxRules
{
    internal const float Gap = 8f;
    private const float Percent = 100f;
    private const float Unknown = 100000f, UnknownStart = -50000f;

    internal static BoxRect Place(BoxRect game, BoxRect screen, bool above, BoxWishes wishes)
    {
        float width = game.Width * wishes.WidthPercent / Percent;
        float height = wishes.RowsHeight > 0f ? wishes.RowsHeight : game.Height * wishes.HeightPercent / Percent;
        if (screen.Width <= 0f || screen.Height <= 0f)
        {
            // a screen without a size says nothing: without this the box would shrink to nothing
            screen = new BoxRect(UnknownStart, UnknownStart, Unknown, Unknown);
        }

        width = Math.Min(screen.Width, width);
        height = Math.Min(screen.Height, Math.Max(wishes.LeastHeight, height));
        float start = above ? game.Y + game.Height + Gap : game.Y;
        float x = Inside(game.X + wishes.MoveRight, screen.X, screen.X + screen.Width - width);
        float y = Inside(start + wishes.MoveUp, screen.Y, screen.Y + screen.Height - height);
        var box = new BoxRect(x, y, width, height);
        if (RuleLog.Due("BoxRules.Place", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BoxRules.Place", RuleLog.DetailSeconds,
                $"BoxRules.Place: {box} - game chat {game}, screen {screen}, above={above}");
        }

        return box;
    }

    private static float Inside(float value, float least, float most)
    {
        float inside = Math.Max(least, Math.Min(most, value));
        if (RuleLog.Due("BoxRules.Inside", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BoxRules.Inside", RuleLog.DetailSeconds, $"BoxRules.Inside: {value:0} -> {inside:0}");
        }

        return inside;
    }
}
