// NameLayer.cs - draws a dark plate behind every name.

using System.Collections.Generic;
using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     Draws a dark plate behind every name, under the text, so a light name is readable over grass and snow (user,
///     2026-12-25). The images are used again for the next text and can never be hit by the mouse.
/// </summary>
internal sealed class NameLayer
{
    private const float Shade = 0.03f;

    // in text sizes, measured from the line the letters stand on
    private const float Above = 0.95f;
    private const float Below = 0.3f;
    private const float Side = 0.14f;

    private readonly RectTransform _area;
    private readonly List<Image> _plates = new();
    private readonly TextMeshProUGUI _text;
    private float _alpha;

    internal NameLayer(TextMeshProUGUI text)
    {
        _text = text;
        RectTransform over = text.rectTransform;
        _area = (RectTransform)new GameObject("Names", typeof(RectTransform)).transform;
        _area.SetParent(over.parent, false);
        _area.SetSiblingIndex(over.GetSiblingIndex()); // drawn before the text, so behind it
        _area.anchorMin = over.anchorMin;
        _area.anchorMax = over.anchorMax;
        _area.pivot = over.pivot;
        _area.offsetMin = over.offsetMin;
        _area.offsetMax = over.offsetMax;
        ModLog.Verbose($"NameLayer: behind {text.name}, place={_area.GetSiblingIndex()}");
    }

    /// How many plates are drawn now.
    internal int Count { get; private set; }

    /// How strong the plates are, 0 to 1.
    internal bool SetAlpha(float alpha)
    {
        bool changed = !Mathf.Approximately(_alpha, alpha);
        _alpha = alpha;
        if (changed)
        {
            _plates.ForEach(p => p.color = new Color(Shade, Shade, Shade, _alpha));
            ModLog.Verbose($"NameLayer.SetAlpha: {alpha:0.00}, plates={_plates.Count}");
        }

        return changed;
    }

    /// After the text changed or moved. Returns how many plates are shown; a name on two lines has two.
    internal int Arrange()
    {
        Count = 0;
        TMP_TextInfo info = _text.textInfo;
        for (int i = 0; i < info.linkCount; i++)
        {
            TMP_LinkInfo link = info.linkInfo[i];
            if (link.linkTextLength > 0 && link.GetLinkID() == ChatLines.NameLink)
            {
                PutName(info.characterInfo, link.linkTextfirstCharacterIndex, link.linkTextLength);
            }
        }

        for (int i = 0; i < _plates.Count; i++)
        {
            _plates[i].enabled = i < Count;
        }

        ModLog.Verbose($"NameLayer.Arrange: links={info.linkCount}, shown={Count}, plates={_plates.Count}");
        return Count;
    }

    private void PutName(TMP_CharacterInfo[] characters, int first, int length)
    {
        int start = first;
        for (int i = first + 1; i <= first + length; i++)
        {
            if (i == first + length || characters[i].lineNumber != characters[start].lineNumber)
            {
                Put(characters[start], characters[i - 1]);
                start = i;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("NameLayer.PutName", RuleLog.StatusSeconds, $"NameLayer.PutName: {length} letters at {first}");
        }
    }

    private void Put(TMP_CharacterInfo first, TMP_CharacterInfo last)
    {
        float size = _text.fontSize;
        RectTransform place = Plate(Count).rectTransform;
        place.anchoredPosition = new Vector2(first.origin - Side * size, first.baseLine - Below * size);
        place.sizeDelta = new Vector2(last.xAdvance - first.origin + Side * 2f * size, (Above + Below) * size);
        Count++;
        if (RuleLog.IsOn())
        {
            ModLog.Every("NameLayer.Put", RuleLog.StatusSeconds,
                $"NameLayer.Put: at {place.anchoredPosition}, size {place.sizeDelta}");
        }
    }

    private Image Plate(int index)
    {
        if (index == _plates.Count)
        {
            Image made = new GameObject("Name", typeof(RectTransform)).AddComponent<Image>();
            made.raycastTarget = false;
            made.color = new Color(Shade, Shade, Shade, _alpha);
            RectTransform place = made.rectTransform;
            place.SetParent(_area, false);
            place.anchorMin = _area.pivot; // the characters are measured from the pivot of the text
            place.anchorMax = _area.pivot;
            place.pivot = Vector2.zero;
            _plates.Add(made);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("NameLayer.Plate", RuleLog.StatusSeconds, $"NameLayer.Plate: {index} of {_plates.Count}");
        }

        return _plates[index];
    }
}
