// PanelParts.cs - the background and the text a box of the mod is made of.

using KydlCore.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>The background and the text a box of the mod is made of. Neither can be hit by the mouse.</summary>
internal static class PanelParts
{
    internal const float Grey = 0.12f;
    internal const float Padding = 6f;
    internal const float PercentToAlpha = 0.01f;

    // an emote up to this height (in text sizes) fits on a line without more space between the lines
    private const float RoomyLine = 1.2f;
    private const float HundredthsOfText = 100f;

    /// The space between the lines, in TextMeshPro's hundredths of the text size, so an emote of this size fits.
    internal static float LineSpacing(float emoteSize)
    {
        float spacing = Mathf.Max(0f, emoteSize - RoomyLine) * HundredthsOfText;
        ModLog.Verbose($"PanelParts.LineSpacing: emote size={emoteSize:0.00}, returns {spacing:0}");
        return spacing;
    }

    internal static Image AddBackground(RectTransform box)
    {
        Image image = new GameObject("Background", typeof(RectTransform)).AddComponent<Image>();
        RectTransform area = image.rectTransform;
        area.SetParent(box, false);
        area.anchorMin = Vector2.zero; // as wide as the box, and it grows up from the newest line
        area.anchorMax = Vector2.right;
        area.pivot = Vector2.zero;
        area.sizeDelta = Vector2.zero;
        image.raycastTarget = false;
        ModLog.Verbose($"PanelParts.AddBackground: under {box.name}");
        return image;
    }

    internal static TextMeshProUGUI AddText(RectTransform box, TextMeshProUGUI gameText)
    {
        TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform area = text.rectTransform;
        area.SetParent(box, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.pivot = new Vector2(0.5f, 0f); // everything is measured from the lower edge, where the newest line is
        area.offsetMin = new Vector2(Padding, Padding);
        area.offsetMax = new Vector2(-Padding, -Padding);
        text.font = gameText.font;
        text.fontSharedMaterial = gameText.fontSharedMaterial;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.BottomLeft; // the newest line is at the bottom, old ones leave at the top
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        ModLog.Verbose($"PanelParts.AddText: material={text.fontSharedMaterial.name}, size={gameText.fontSize}");
        return text;
    }
}
