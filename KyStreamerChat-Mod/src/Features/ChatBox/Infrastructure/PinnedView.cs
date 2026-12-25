// PinnedView.cs - the gifts, donations and raids that stay above the chat box for a while.

using KydlCore.Common;
using KyStreamerChat.Features.Emotes.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     The gifts, donations and raids that stay above the chat box for a while: a second small box, written like the
///     lines of the chat. Like the chat box it never takes a click.
/// </summary>
internal sealed class PinnedView
{
    private const float Gap = 4f;
    private readonly Image _background;
    private readonly RectTransform _box;
    private readonly EmoteLayer _emotes;
    private readonly CanvasGroup _group;
    private readonly NameLayer _names;
    private readonly TextMeshProUGUI _text;
    private (float, float, float, string) _arranged;

    internal PinnedView(Canvas canvas, TextMeshProUGUI gameText, EmotePictures pictures)
    {
        var root = new GameObject("KyStreamerChat pinned", typeof(RectTransform), typeof(CanvasGroup));
        _box = (RectTransform)root.transform;
        _box.SetParent(canvas.transform, false);
        _box.anchorMin = Vector2.zero; // measured from the lower left corner of the screen, like the chat box
        _box.anchorMax = Vector2.zero;
        _box.pivot = Vector2.zero;
        _group = root.GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;
        _background = PanelParts.AddBackground(_box);
        _text = PanelParts.AddText(_box, gameText);
        _names = new NameLayer(_text);
        _emotes = new EmoteLayer(_text, pictures);
        root.SetActive(false);
        ModLog.Verbose($"PinnedView: made, font={_text.font.name}");
    }

    /// How many gifts, donations and raids are pinned now.
    internal int Count => _box.gameObject.activeSelf ? _names.Support + _names.Raids : 0;

    internal bool ClickThrough => !_group.blocksRaycasts && !_group.interactable && !_background.raycastTarget &&
                                  !_text.raycastTarget;

    internal bool SetAlpha(float alpha)
    {
        bool changed = !Mathf.Approximately(_group.alpha, alpha);
        _group.alpha = alpha;
        if (RuleLog.IsOn() && ModLog.IsDue("PinnedView.SetAlpha", RuleLog.DetailSeconds))
        {
            ModLog.Every("PinnedView.SetAlpha", RuleLog.DetailSeconds, $"PinnedView.SetAlpha: {alpha:0.00}");
        }

        return changed;
    }

    /// Every frame. <c>over</c>: the left edge, the upper edge of the chat's lines, the width, and the height of the
    /// screen. Returns whether something is pinned.
    internal bool Show(string text, Rect over, (float Text, float Emote) size, double seconds,
        (int Background, int Names, int Support, int Raids) percent)
    {
        bool pinned = text.Length > 0;
        if (_box.gameObject.activeSelf != pinned)
        {
            _box.gameObject.SetActive(pinned);
            ModLog.Verbose($"PinnedView.Show: pinned={pinned}");
        }

        if (pinned)
        {
            Arrange(text, over.width, size);
            float height = _text.renderedHeight + PanelParts.Padding * 2f;
            _box.sizeDelta = new Vector2(over.width, height);
            _box.anchoredPosition = new Vector2(over.x, Mathf.Min(over.y + Gap, over.height - height));
            _background.rectTransform.sizeDelta = new Vector2(0f, height);
            _background.color = new Color(PanelParts.Grey, PanelParts.Grey, PanelParts.Grey,
                percent.Background * PanelParts.PercentToAlpha);
            _names.SetAlpha(percent.Names * PanelParts.PercentToAlpha, 0f, percent.Support * PanelParts.PercentToAlpha,
                percent.Raids * PanelParts.PercentToAlpha);
            _emotes.Animate(seconds);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("PinnedView.Show", RuleLog.DetailSeconds))
        {
            ModLog.Every("PinnedView.Show", RuleLog.DetailSeconds, $"PinnedView.Show: {Count} at " +
                                                                   $"{_box.anchoredPosition}");
        }

        return pinned;
    }

    private void Arrange(string text, float width, (float Text, float Emote) size)
    {
        (float, float, float, string) arranged = (width, size.Text, size.Emote, text);
        if (_arranged != arranged)
        {
            _arranged = arranged;
            _box.sizeDelta = new Vector2(width, _box.sizeDelta.y);
            _text.text = text;
            _text.fontSize = size.Text;
            _text.lineSpacing = PanelParts.LineSpacing(size.Emote);
            _text.ForceMeshUpdate(true);
            _emotes.Arrange(size.Emote);
            _names.Arrange();
            ModLog.Verbose($"PinnedView.Arrange: length={text.Length}, rows={_text.textInfo.lineCount}");
        }
    }
}
