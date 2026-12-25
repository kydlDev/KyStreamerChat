// NameColour.cs - the colour in which the name of a viewer is shown.

using System;
using System.Globalization;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     The colour the viewer chose, made lighter when it is too dark to read over the game. A viewer without a colour
///     gets one from a fixed list, always the same for the same name.
/// </summary>
internal static class NameColour
{
    internal const double LeastBrightness = 0.62d;
    private const int HexLength = 7;
    private const int Channels = 3;
    private const int CharactersPerChannel = 2;
    private const double Full = 255d;
    private const double LighterStep = 0.1d;
    private const uint HashStart = 2166136261;
    private const uint HashStep = 16777619;

    // how bright the eye sees red, green and blue
    private static readonly double[] Weights = { 0.299d, 0.587d, 0.114d };

    private static readonly string[] Spare =
    {
        "#FF7F50", "#9ACD32", "#5FC9F8", "#FFB347", "#DA8FFF", "#2ED6B5", "#FF8FA3", "#F2D94E"
    };

    /// The colour as <c>#RRGGBB</c>, readable on any background of the game.
    internal static string Of(string chosen, string author)
    {
        double[] rgb = Parse(chosen) ?? Parse(SpareFor(author ?? ""));
        while (Brightness(rgb) < LeastBrightness)
        {
            for (int i = 0; i < Channels; i++)
            {
                rgb[i] += (1d - rgb[i]) * LighterStep;
            }
        }

        string colour = "#" + Hex(rgb[0]) + Hex(rgb[1]) + Hex(rgb[Channels - 1]);
        if (RuleLog.Due("NameColour.Of", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NameColour.Of", RuleLog.StatusSeconds, $"NameColour.Of: chosen={chosen}, returns {colour}");
        }

        return colour;
    }

    private static double[] Parse(string hex)
    {
        double[] rgb = null;
        if (hex != null && hex.Length == HexLength && hex[0] == '#' && int.TryParse(hex.Substring(1),
                NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _))
        {
            rgb = new double[Channels];
            for (int i = 0; i < Channels; i++)
            {
                string part = hex.Substring(1 + i * CharactersPerChannel, CharactersPerChannel);
                rgb[i] = int.Parse(part, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture) / Full;
            }
        }

        if (RuleLog.Due("NameColour.Parse", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NameColour.Parse", RuleLog.StatusSeconds,
                $"NameColour.Parse: hex={hex}, valid={rgb != null}");
        }

        return rgb;
    }

    private static double Brightness(double[] rgb)
    {
        double sum = 0d;
        for (int i = 0; i < Channels; i++)
        {
            sum += rgb[i] * Weights[i];
        }

        if (RuleLog.Due("NameColour.Brightness", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NameColour.Brightness", RuleLog.StatusSeconds, $"NameColour.Brightness: returns {sum:0.00}");
        }

        return sum;
    }

    // not GetHashCode: that may differ from one game start to the next
    private static string SpareFor(string author)
    {
        uint hash = HashStart;
        foreach (char c in author)
        {
            hash = unchecked((hash ^ c) * HashStep);
        }

        string colour = Spare[hash % (uint)Spare.Length];
        if (RuleLog.Due("NameColour.SpareFor", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NameColour.SpareFor", RuleLog.StatusSeconds, $"NameColour.SpareFor: returns {colour}");
        }

        return colour;
    }

    private static string Hex(double channel)
    {
        string hex = ((int)Math.Round(channel * Full)).ToString("X2", CultureInfo.InvariantCulture);
        if (RuleLog.Due("NameColour.Hex", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NameColour.Hex", RuleLog.StatusSeconds, $"NameColour.Hex: {channel:0.00} -> {hex}");
        }

        return hex;
    }
}
