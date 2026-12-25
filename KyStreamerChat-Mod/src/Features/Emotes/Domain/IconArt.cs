// IconArt.cs - draws the icons before a name.

using System;
using System.Collections.Generic;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Draws the icons before a name, made for this mod: a rounded badge in the colour of the platform with its first
///     letter, a golden star for a subscriber, a heart for a gift or a donation, arrows for a raid. Drawn from lines,
///     so every size is sharp.
/// </summary>
internal static class IconArt
{
    internal const int Side = 64;
    private const int BytesPerPixel = 4;
    private const float Middle = 0.5f;
    private const float Half = 0.46f, Corner = 0.16f;
    private const float Pen = 0.075f;
    private const int StarPoints = 5;
    private const float StarMiddle = 0.53f, StarTip = 0.38f, StarNotch = 0.17f;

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
        { ChatIcon.Subscriber, (new byte[] { 30, 42, 84 }, new byte[] { 255, 205, 60 }, new float[0][]) },
        {
            ChatIcon.Raid,
            (new byte[] { 214, 84, 24 }, White,
                new[]
                {
                    new[] { 0.27f, 0.3f, 0.46f, 0.5f }, new[] { 0.46f, 0.5f, 0.27f, 0.7f },
                    new[] { 0.52f, 0.3f, 0.71f, 0.5f }, new[] { 0.71f, 0.5f, 0.52f, 0.7f }
                })
        },
        {
            ChatIcon.Thanks,
            (new byte[] { 116, 58, 176 }, White,
                new[]
                {
                    new[] { 0.35f, 0.4f, 0.5f, 0.63f }, new[] { 0.65f, 0.4f, 0.5f, 0.63f },
                    new[] { 0.4f, 0.37f, 0.5f, 0.52f }, new[] { 0.6f, 0.37f, 0.5f, 0.52f },
                    new[] { 0.33f, 0.46f, 0.5f, 0.69f }, new[] { 0.67f, 0.46f, 0.5f, 0.69f }
                })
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
            float body = Cover(ToBadge(x, y));
            float letter = icon == ChatIcon.Subscriber ? Cover(ToStar(x, y)) : 0f;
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
        if (RuleLog.Due("IconArt.Cover", RuleLog.DetailSeconds))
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
        if (RuleLog.Due("IconArt.ToBadge", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IconArt.ToBadge", RuleLog.DetailSeconds, $"IconArt.ToBadge: {x:0.00}, {y:0.00}: " +
                                                                    $"{distance:0.00}");
        }

        return distance;
    }

    // every point of a star looks the same: the pixel is turned into the first one, whose one edge gives the distance
    private static float ToStar(float x, float y)
    {
        const double part = 2d * Math.PI / StarPoints;
        double angle = Math.Atan2(x - Middle, StarMiddle - y);
        angle = Math.Abs(angle - part * Math.Round(angle / part));
        float away = Length(x - Middle, y - StarMiddle);
        double across = away * Math.Sin(angle), along = away * Math.Cos(angle);
        double notchAcross = StarNotch * Math.Sin(part / 2d), notchAlong = StarNotch * Math.Cos(part / 2d);
        double edgeAlong = StarTip - notchAlong;
        double edge = Math.Sqrt(edgeAlong * edgeAlong + notchAcross * notchAcross);
        float distance = (float)((across * edgeAlong - (StarTip - along) * notchAcross) / edge);
        if (RuleLog.Due("IconArt.ToStar", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IconArt.ToStar", RuleLog.DetailSeconds, $"IconArt.ToStar: returns {distance:0.00}");
        }

        return distance;
    }

    private static float ToLine(float x, float y, float[] line)
    {
        float dx = line[2] - line[0], dy = line[3] - line[1];
        float along = ((x - line[0]) * dx + (y - line[1]) * dy) / (dx * dx + dy * dy);
        along = Math.Max(0f, Math.Min(1f, along));
        float distance = Length(x - line[0] - along * dx, y - line[1] - along * dy);
        if (RuleLog.Due("IconArt.ToLine", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IconArt.ToLine", RuleLog.DetailSeconds, $"IconArt.ToLine: returns {distance:0.00}");
        }

        return distance;
    }

    private static float Length(float x, float y)
    {
        float length = (float)Math.Sqrt(x * x + y * y);
        if (RuleLog.Due("IconArt.Length", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IconArt.Length", RuleLog.DetailSeconds, $"IconArt.Length: returns {length:0.00}");
        }

        return length;
    }
}
