// NameLayer.cs - draws the plates behind the names and the strips behind the messages for the streamer.

using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Domain;
using TMPro;
using UnityEngine;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     Draws a dark plate behind every name, so a light name is readable over grass and snow, and a golden strip behind
///     every message that is meant for the streamer (user, 2026-12-25).
/// </summary>
internal sealed class NameLayer
{
    private const char NewLine = '\n';

    // in text sizes, measured from the line the letters stand on
    private const float Above = 0.95f;
    private const float Below = 0.3f;
    private const float Side = 0.14f;

    private static readonly Color Dark = new(0.03f, 0.03f, 0.03f, 0f);
    private static readonly Color Gold = new(0.86f, 0.6f, 0.1f, 0f);

    private readonly PlatePool _names;
    private readonly PlatePool _strips;
    private readonly TextMeshProUGUI _text;

    internal NameLayer(TextMeshProUGUI text)
    {
        _text = text;
        _strips = new PlatePool("Messages for the streamer", text, Gold);
        _names = new PlatePool("Names", text, Dark);
        ModLog.Verbose($"NameLayer: behind {text.name}");
    }

    /// How many names have a plate now; a name on two lines has two.
    internal int Names => _names.Count;

    /// How many messages for the streamer are shown now.
    internal int Strips => _strips.Count;

    /// How strong the plates and the strips are, 0 to 1.
    internal bool SetAlpha(float names, float strips)
    {
        bool changed = _names.SetAlpha(names);
        changed |= _strips.SetAlpha(strips);
        if (RuleLog.IsOn())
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
        TMP_TextInfo info = _text.textInfo;
        for (int i = 0; i < info.linkCount; i++)
        {
            TMP_LinkInfo link = info.linkInfo[i];
            string id = link.GetLinkID();
            bool forStreamer = id == ChatLines.ForStreamerLink;
            if (link.linkTextLength > 0 && (forStreamer || id == ChatLines.NameLink))
            {
                PutName(info.characterInfo, link.linkTextfirstCharacterIndex, link.linkTextLength);
            }

            if (link.linkTextLength > 0 && forStreamer)
            {
                PutStrip(info, link.linkTextfirstCharacterIndex);
            }
        }

        int shown = _names.End() + _strips.End();
        ModLog.Verbose($"NameLayer.Arrange: links={info.linkCount}, names={Names}, for the streamer={Strips}");
        return shown;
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

        if (RuleLog.IsOn())
        {
            ModLog.Every("NameLayer.PutName", RuleLog.StatusSeconds, $"NameLayer.PutName: {length} letters at {first}");
        }
    }

    // from the line of the name to the last line of the message, as wide as the text
    private void PutStrip(TMP_TextInfo info, int first)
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
        _strips.Put(new Vector2(area.xMin - Side * size, bottom),
            new Vector2(area.width + Side * 2f * size, top - bottom));
        if (RuleLog.IsOn())
        {
            ModLog.Every("NameLayer.PutStrip", RuleLog.StatusSeconds,
                $"NameLayer.PutStrip: characters {first} to {last}, height {top - bottom:0}");
        }
    }
}
