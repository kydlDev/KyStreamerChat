// IconArt.cs - draws the small icons before a name.

using System;
using System.Collections.Generic;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Draws the small icons before a name, made for this mod: a rounded badge in the colour of the platform with its
///     first letter, and a golden shield with a tick for a moderator. Drawn from lines, so every size is sharp.
/// </summary>
internal static class IconArt
{
    internal const int Side = 64;
    private const int BytesPerPixel = 4;
    private const float Middle = 0.5f;
    private const float Half = 0.46f, Corner = 0.16f;
    private const float Pen = 0.075f;
    private const float ShieldTop = 0.06f, ShieldHalf = 0.4f, ShieldBend = 0.45f, ShieldPoint = 0.96f;

    private static readonly byte[] White = { 255, 255, 255 };
    private static readonly byte[] Dark = { 20, 20, 20 };

    // the colour of the badge, the colour of the letter, and the letter as lines: x and y from the upper left, 0 to 1
    private static readonly Dictionary<ChatIcon, (byte[] Badge, byte[] Ink, float[][] Lines)> Drawings = new()
    {
        {
            ChatIcon.Twitch,
            (new byte[] { 145, 70, 255 }, White,
                new[] { new[] { 0.27f, 0.29f, 0.73f, 0.29f }, new[] { 0.5f, 0.29f, 0.5f, 0.75f } })
        },
        {
            ChatIcon.YouTube,
            (new byte[] { 225, 30, 30 }, White,
                new[]
                {
                    new[] { 0.29f, 0.27f, 0.5f, 0.52f }, new[] { 0.71f, 0.27f, 0.5f, 0.52f },
                    new[] { 0.5f, 0.52f, 0.5f, 0.75f }
                })
        },
        {
            ChatIcon.Kick,
            (new byte[] { 83, 230, 40 }, Dark,
                new[]
                {
                    new[] { 0.34f, 0.26f, 0.34f, 0.75f }, new[] { 0.7f, 0.26f, 0.36f, 0.54f },
                    new[] { 0.47f, 0.46f, 0.71f, 0.75f }
                })
        },
        {
            ChatIcon.Moderator,
            (new byte[] { 226, 174, 40 }, Dark,
                new[] { new[] { 0.32f, 0.45f, 0.46f, 0.61f }, new[] { 0.46f, 0.61f, 0.69f, 0.3f } })
        }
    };

    /// Four bytes per pixel, Side by Side, row by row from the bottom, the way Unity wants a texture.
    internal static byte[] Draw(ChatIcon icon)
    {
        byte[] pixels = new byte[Side * Side * BytesPerPixel];
        (byte[] badge, byte[] ink, float[][] lines) = Drawings[icon];
        for (int i = 0; i < Side * Side; i++)
        {
            float x = (i % Side + Middle) / Side, y = 1f - (i / Side + Middle) / Side;
            float body = Cover(icon == ChatIcon.Moderator ? ToShield(x, y) : ToBadge(x, y));
            float letter = 0f;
            foreach (float[] line in lines)
            {
                letter = Math.Max(letter, Cover(ToLine(x, y, line) - Pen));
            }

            for (int c = 0; c < BytesPerPixel - 1; c++)
            {
                pixels[i * BytesPerPixel + c] = (byte)(badge[c] + (ink[c] - badge[c]) * letter);
            }

            pixels[i * BytesPerPixel + BytesPerPixel - 1] = (byte)(body * byte.MaxValue);
        }

        RuleLog.Verbose($"IconArt.Draw: {icon}, returns {pixels.Length} bytes");
        return pixels;
    }

    // how much of a pixel is covered: the distance to an edge, in pixels, gives a smooth edge
    private static float Cover(float distance)
    {
        float cover = Math.Max(0f, Math.Min(1f, Middle - distance * Side));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("IconArt.Cover", RuleLog.DetailSeconds, $"IconArt.Cover: {distance:0.000} is {cover:0.00}");
        }

        return cover;
    }

    private static float ToBadge(float x, float y)
    {
        float dx = Math.Abs(x - Middle) - (Half - Corner), dy = Math.Abs(y - Middle) - (Half - Corner);
        float outside = Length(Math.Max(dx, 0f), Math.Max(dy, 0f));
        float distance = outside + Math.Min(Math.Max(dx, dy), 0f) - Corner;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("IconArt.ToBadge", RuleLog.DetailSeconds, $"IconArt.ToBadge: {x:0.00}, {y:0.00}: " +
                $"{distance:0.00}");
        }

        return distance;
    }

    private static float ToShield(float x, float y)
    {
        float below = Math.Max(0f, Math.Min(1f, (y - ShieldBend) / (ShieldPoint - ShieldBend)));
        float half = ShieldHalf * (float)Math.Sqrt(1f - below * below);
        float distance = Math.Max(Math.Abs(x - Middle) - half, Math.Max(ShieldTop - y, y - ShieldPoint));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("IconArt.ToShield", RuleLog.DetailSeconds,
                $"IconArt.ToShield: {x:0.00}, {y:0.00}: {distance:0.00}");
        }

        return distance;
    }

    private static float ToLine(float x, float y, float[] line)
    {
        float dx = line[2] - line[0], dy = line[3] - line[1];
        float along = ((x - line[0]) * dx + (y - line[1]) * dy) / (dx * dx + dy * dy);
        along = Math.Max(0f, Math.Min(1f, along));
        float distance = Length(x - line[0] - along * dx, y - line[1] - along * dy);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("IconArt.ToLine", RuleLog.DetailSeconds, $"IconArt.ToLine: returns {distance:0.00}");
        }

        return distance;
    }

    private static float Length(float x, float y)
    {
        float length = (float)Math.Sqrt(x * x + y * y);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("IconArt.Length", RuleLog.DetailSeconds, $"IconArt.Length: returns {length:0.00}");
        }

        return length;
    }
}
