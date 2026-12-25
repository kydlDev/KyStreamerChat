// PlatePool.cs - plain coloured plates behind the text of the chat box.

using System.Collections.Generic;
using KydlCore.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     Plain coloured plates behind the text of the chat box. The images are used again for the next text and can never
///     be hit by the mouse.
/// </summary>
internal sealed class PlatePool
{
    private readonly RectTransform _area;
    private readonly List<Image> _plates = new();
    private Color _colour;

    /// The pool that is made last lies closest to the text.
    internal PlatePool(string name, TextMeshProUGUI text, Color colour)
    {
        _colour = colour;
        RectTransform over = text.rectTransform;
        _area = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        _area.SetParent(over.parent, false);
        _area.SetSiblingIndex(over.GetSiblingIndex()); // drawn before the text, so behind it
        _area.anchorMin = over.anchorMin;
        _area.anchorMax = over.anchorMax;
        _area.pivot = over.pivot;
        _area.offsetMin = over.offsetMin;
        _area.offsetMax = over.offsetMax;
        ModLog.Verbose($"PlatePool: {name} behind {text.name}, place={_area.GetSiblingIndex()}");
    }

    /// How many plates are drawn now.
    internal int Count { get; private set; }

    /// How strong the plates are, 0 to 1. Returns whether that is new.
    internal bool SetAlpha(float alpha)
    {
        bool changed = !Mathf.Approximately(_colour.a, alpha);
        if (changed)
        {
            _colour.a = alpha;
            _plates.ForEach(p => p.color = _colour);
            ModLog.Verbose($"PlatePool.SetAlpha: {_area.name}, {alpha:0.00}, plates={_plates.Count}");
        }

        return changed;
    }

    /// A new text: every plate is free again until Put uses it.
    internal int Begin()
    {
        int before = Count;
        Count = 0;
        ModLog.Verbose($"PlatePool.Begin: {_area.name}, shown before={before}");
        return before;
    }

    /// One plate, from its lower left corner, in the units of the text.
    internal int Put(Vector2 corner, Vector2 size)
    {
        if (Count == _plates.Count)
        {
            _plates.Add(Make());
        }

        RectTransform place = _plates[Count].rectTransform;
        place.anchoredPosition = corner;
        place.sizeDelta = size;
        Count++;
        if (RuleLog.IsOn() && ModLog.IsDue($"PlatePool.Put {_area.name}", RuleLog.StatusSeconds))
        {
            ModLog.Every($"PlatePool.Put {_area.name}", RuleLog.StatusSeconds,
                $"PlatePool.Put: {_area.name} at {corner}, size {size}");
        }

        return Count;
    }

    /// Hides the plates that are still free. Returns how many are shown.
    internal int End()
    {
        for (int i = 0; i < _plates.Count; i++)
        {
            _plates[i].enabled = i < Count;
        }

        ModLog.Verbose($"PlatePool.End: {_area.name}, shown={Count} of {_plates.Count}");
        return Count;
    }

    private Image Make()
    {
        Image made = new GameObject("Plate", typeof(RectTransform)).AddComponent<Image>();
        made.raycastTarget = false;
        made.color = _colour;
        RectTransform place = made.rectTransform;
        place.SetParent(_area, false);
        place.anchorMin = _area.pivot; // the characters are measured from the pivot of the text
        place.anchorMax = _area.pivot;
        place.pivot = Vector2.zero;
        ModLog.Verbose($"PlatePool.Make: {_area.name}, number {_plates.Count}");
        return made;
    }
}
