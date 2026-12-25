// NameLayer.cs - draws the plates behind the names and the strips behind the messages for the streamer.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Domain;
using TMPro;
using UnityEngine;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     Draws a dark plate behind every name, so a light name is readable over grass and snow, and a golden strip behind
///     every message that is meant for the streamer, and a purple one behind every subscription, gift and donation, and
///     an orange one behind every raid (user, 2026-12-25).
/// </summary>
internal sealed class NameLayer
{
    private const char NewLine = '\n';

    // in text sizes, measured from the line the letters stand on
    internal const float Above = 0.95f;
    private const float Below = 0.3f;
    private const float Side = 0.14f, BothSides = 0.28f;

    private static readonly Color Dark = new(0.03f, 0.03f, 0.03f, 0f);
    private static readonly Color Gold = new(0.86f, 0.6f, 0.1f, 0f);
    private static readonly Color Purple = new(0.42f, 0.18f, 0.68f, 0f);
    private static readonly Color Orange = new(0.8f, 0.26f, 0.08f, 0f);
    private readonly List<float> _lines = new();

    private readonly PlatePool _names;
    private readonly PlatePool _raids;
    private readonly PlatePool _strips;
    private readonly PlatePool _support;
    private readonly TextMeshProUGUI _text;

    internal NameLayer(TextMeshProUGUI text)
    {
        _text = text;
        _strips = new PlatePool("Messages for the streamer", text, Gold);
        _support = new PlatePool("Support", text, Purple);
        _raids = new PlatePool("Raids", text, Orange);
        _names = new PlatePool("Names", text, Dark);
        ModLog.Verbose($"NameLayer: behind {text.name}");
    }

    /// How many names have a plate now; a name on two lines has two.
    internal int Names => _names.Count;

    /// How many messages for the streamer are shown now.
    internal int Strips => _strips.Count;

    /// How many subscriptions, gifts and donations are shown now.
    internal int Support => _support.Count;

    /// How many raids are shown now.
    internal int Raids => _raids.Count;

    /// How many messages start above this height, measured from the lower edge of the text.
    internal int StartingAbove(float height)
    {
        int above = _lines.Count(l => l > height);
        if (RuleLog.IsOn() && ModLog.IsDue("NameLayer.StartingAbove", RuleLog.DetailSeconds))
        {
            ModLog.Every("NameLayer.StartingAbove", RuleLog.DetailSeconds,
                $"NameLayer.StartingAbove: {above} of {_lines.Count} above {height:0}");
        }

        return above;
    }

    /// How strong the plates and the strips are, 0 to 1.
    internal bool SetAlpha(float names, float strips, float support, float raids)
    {
        bool changed = _names.SetAlpha(names);
        changed |= _strips.SetAlpha(strips);
        changed |= _support.SetAlpha(support);
        changed |= _raids.SetAlpha(raids);
        if (RuleLog.IsOn() && ModLog.IsDue("NameLayer.SetAlpha", RuleLog.DetailSeconds))
        {
            ModLog.Every("NameLayer.SetAlpha", RuleLog.DetailSeconds, $"NameLayer.SetAlpha: changed={changed}");
        }

        return changed;
    }

    /// After the text changed or moved. Returns how many plates and strips are shown.
    internal int Arrange()
    {
        _names.Begin();
        _strips.Begin();
        _support.Begin();
        _raids.Begin();
        _lines.Clear();
        TMP_TextInfo info = _text.textInfo;
        for (int i = 0; i < info.linkCount; i++)
        {
            TMP_LinkInfo link = info.linkInfo[i];
            string id = link.GetLinkID();
            PlatePool strip = StripOf(id);
            if (link.linkTextLength > 0 && (strip != null || id == ChatLines.NameLink))
            {
                PutName(info.characterInfo, link.linkTextfirstCharacterIndex, link.linkTextLength);
                _lines.Add(info.characterInfo[link.linkTextfirstCharacterIndex].baseLine);
            }

            if (link.linkTextLength > 0 && strip != null)
            {
                PutStrip(strip, info, link.linkTextfirstCharacterIndex);
            }
        }

        int shown = _names.End() + _strips.End() + _support.End() + _raids.End();
        ModLog.Verbose($"NameLayer.Arrange: links={info.linkCount}, names={Names}, for the streamer={Strips}, " +
                       $"support={Support}, raids={Raids}");
        return shown;
    }

    private PlatePool StripOf(string link)
    {
        PlatePool strip = link switch
        {
            ChatLines.ForStreamerLink => _strips,
            ChatLines.SupportLink => _support,
            ChatLines.RaidLink => _raids,
            _ => null
        };
        if (RuleLog.IsOn() && ModLog.IsDue("NameLayer.StripOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("NameLayer.StripOf", RuleLog.StatusSeconds, $"NameLayer.StripOf: {link}, {strip != null}");
        }

        return strip;
    }

    private void PutName(TMP_CharacterInfo[] characters, int first, int length)
    {
        int start = first;
        float size = _text.fontSize;
        for (int i = first + 1; i <= first + length; i++)
        {
            if (i == first + length || characters[i].lineNumber != characters[start].lineNumber)
            {
                float left = characters[start].origin - Side * size;
                float right = characters[i - 1].xAdvance + Side * size;
                _names.Put(new Vector2(left, characters[start].baseLine - Below * size),
                    new Vector2(right - left, (Above + Below) * size));
                start = i;
            }
        }

        if (RuleLog.IsOn() && ModLog.IsDue("NameLayer.PutName", RuleLog.StatusSeconds))
        {
            ModLog.Every("NameLayer.PutName", RuleLog.StatusSeconds, $"NameLayer.PutName: {length} letters at {first}");
        }
    }

    // from the line of the name to the last line of the message, as wide as the text
    private void PutStrip(PlatePool strip, TMP_TextInfo info, int first)
    {
        int last = first;
        while (last + 1 < info.characterCount && info.characterInfo[last + 1].character != NewLine)
        {
            last++;
        }

        float size = _text.fontSize;
        Rect area = _text.rectTransform.rect;
        float top = info.characterInfo[first].baseLine + Above * size;
        float bottom = info.characterInfo[last].baseLine - Below * size;
        strip.Put(new Vector2(area.xMin - Side * size, bottom),
            new Vector2(area.width + BothSides * size, top - bottom));
        if (RuleLog.IsOn() && ModLog.IsDue("NameLayer.PutStrip", RuleLog.StatusSeconds))
        {
            ModLog.Every("NameLayer.PutStrip", RuleLog.StatusSeconds,
                $"NameLayer.PutStrip: characters {first} to {last}, height {top - bottom:0}");
        }
    }
}
