// ChatBoxView.cs - the chat box on the screen: a text over the game that never takes a click.

using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     The chat box on the screen. Every part of the game's interface has a canvas of its own, and so has the box:
///     right behind the game's chat, in the game's scale and font. It has no raycaster and nothing in it can be hit by
///     the mouse, so every click goes to the game (Valheim 1.0.32).
/// </summary>
internal sealed class ChatBoxView
{
    private const float Grey = PanelParts.Grey;
    private const float LeastSide = 40f;
    private const float LeastRow = 20f;
    private const float Padding = PanelParts.Padding;
    private const float PercentToAlpha = PanelParts.PercentToAlpha;
    private const int RowsBeforePlaced = 50;

    private readonly Image _background;
    private readonly RectTransform _box;
    private readonly Canvas _canvas;
    private readonly EmoteLayer _emotes;
    private readonly GameChatPlace _game;
    private readonly CanvasGroup _group;
    private readonly RowMeter _meter;
    private readonly NameLayer _names;
    private readonly PinnedView _pins;
    private readonly TextMeshProUGUI _text;
    private readonly WritableText _writable;
    private (float, float, float, int, string) _arranged;
    private float _chosenHeight;
    private float _newestHeight;
    private int _rows;
    private float _rowsHeight;

    internal ChatBoxView(Chat chat, EmotePictures pictures)
    {
        _game = new GameChatPlace(chat);
        _canvas = new GameObject("KyStreamerChat canvas", typeof(RectTransform)).AddComponent<Canvas>();
        _canvas.transform.SetParent(chat.m_chatWindow.parent, false);
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = chat.m_chatWindow.GetComponent<Canvas>().sortingOrder - 1;
        var root = new GameObject("KyStreamerChat box", typeof(RectTransform), typeof(CanvasGroup), typeof(RectMask2D));
        _box = (RectTransform)root.transform;
        _box.SetParent(_canvas.transform, false);
        _box.anchorMin = Vector2.zero; // measured from the lower left corner of the screen
        _box.anchorMax = Vector2.zero;
        _box.pivot = Vector2.zero;
        _group = root.GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;
        _background = PanelParts.AddBackground(_box);
        _text = PanelParts.AddText(_box, chat.m_output);
        _meter = new RowMeter(_text);
        _writable = new WritableText(character => Missing(character) == 0);
        _names = new NameLayer(_text);
        _emotes = new EmoteLayer(_text, pictures);
        _pins = new PinnedView(_canvas, chat.m_output, pictures);
        ModLog.Verbose($"ChatBoxView: made, order={_canvas.sortingOrder}, font={_text.font.name}");
    }

    /// False once the game destroyed it (the world was left).
    internal bool Alive => _box != null && _game.Alive;

    /// Nothing in the box can be hit by the mouse (a test checks it in the game).
    internal bool ClickThrough
    {
        get
        {
            bool alone = _canvas.GetComponent<GraphicRaycaster>() == null;
            bool box = alone && !_group.blocksRaycasts && !_group.interactable;
            return box && !_background.raycastTarget && !_text.raycastTarget && _pins.ClickThrough;
        }
    }

    internal bool Typing => _game.Typing;

    internal string Text => _text.text;
    internal int Emotes => _emotes.Count;
    internal int Names => _names.Names;
    internal int ForStreamer => _names.Strips;
    internal int Support => _names.Support;
    internal int Raids => _names.Raids;
    internal float Height => _box.sizeDelta.y;
    internal int Pins => _pins.Count;

    /// How many of the oldest messages of the streams are above the upper edge of the box.
    internal int Hidden => _names.StartingAbove(_box.sizeDelta.y - Padding);

    /// How many rows the box has room for; before it has a place nobody knows yet.
    internal int RowsThatFit
    {
        get
        {
            int fit = _chosenHeight > 0f ? _meter.Fit(_chosenHeight) : RowsBeforePlaced;
            return _rows > 0 ? _rows : fit;
        }
    }

    internal float Alpha => _box.gameObject.activeSelf ? _group.alpha : 0f;

    /// Really to be seen: drawn by a canvas, big enough for a line, with text in it, and inside the screen.
    internal bool OnScreen
    {
        get
        {
            BoxRect screen = _game.Whole();
            bool drawn = Alpha > 0f && _canvas.isActiveAndEnabled && _text.textInfo.characterCount > 0;
            bool big = _box.rect.width >= LeastSide && _box.rect.height >= LeastRow;
            bool inside = _box.anchoredPosition.x < screen.Width && _box.anchoredPosition.y < screen.Height;
            return drawn && big && inside;
        }
    }

    /// The text without the characters the font of the game cannot draw.
    internal string Writable(string text)
    {
        string writable = _writable.Keep(text);
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.Writable", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxView.Writable", RuleLog.StatusSeconds,
                $"ChatBoxView.Writable: length {text.Length} -> {writable.Length}");
        }

        return writable;
    }

    /// How many characters of a text neither the font nor the ones that stand in for it can draw.
    internal int Missing(string text)
    {
        _text.font.HasCharacters(text, out uint[] missing, true, true);
        int count = missing?.Length ?? 0;
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.Missing", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxView.Missing", RuleLog.StatusSeconds,
                $"ChatBoxView.Missing: {count} of {text.Length} characters");
        }

        return count;
    }

    internal bool SetText(string text)
    {
        _text.text = text;
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.SetText", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxView.SetText", RuleLog.StatusSeconds, $"ChatBoxView.SetText: length={text.Length}");
        }

        return _text.text == text;
    }

    internal bool SetAlpha(float alpha)
    {
        bool visible = alpha > 0f;
        if (_box.gameObject.activeSelf != visible)
        {
            _box.gameObject.SetActive(visible);
            ModLog.Verbose($"ChatBoxView.SetAlpha: visible={visible}");
        }

        _group.alpha = alpha;
        _pins.SetAlpha(alpha);
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.SetAlpha", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxView.SetAlpha", RuleLog.DetailSeconds, $"ChatBoxView.SetAlpha: alpha={alpha:0.00}");
        }

        return _box.gameObject.activeSelf == visible;
    }

    /// How many rows of text the box shows; 0 = its height decides. Returns whether that is new.
    internal bool SetRows(int rows)
    {
        bool changed = _rows != rows;
        _rows = rows;
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.SetRows", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxView.SetRows", RuleLog.DetailSeconds, $"ChatBoxView.SetRows: {rows}, new={changed}");
        }

        return changed;
    }

    /// Puts the box where the player wants it. Returns the place on the screen.
    internal BoxRect Place(bool above, BoxWishes wishes, int textSize,
        (int Background, int Names, int Mentions, int Support, int Raids) percent)
    {
        _canvas.scaleFactor = _game.Scale; // follows the GUI scale of the game's settings
        wishes.RowsHeight = _rows > 0 ? _rowsHeight : 0f;
        wishes.LeastHeight = _newestHeight;
        BoxRect place = BoxRules.Place(_game.Rect(), _game.Whole(), above, wishes);
        _chosenHeight = place.Height;
        _box.sizeDelta = new Vector2(place.Width, _rows > 0 ? _chosenHeight : _meter.Whole(_chosenHeight));
        _box.anchoredPosition = new Vector2(place.X, place.Y);
        _text.fontSize = textSize;
        _background.color = new Color(Grey, Grey, Grey, percent.Background * PercentToAlpha);
        _names.SetAlpha(percent.Names * PercentToAlpha, percent.Mentions * PercentToAlpha,
            percent.Support * PercentToAlpha, percent.Raids * PercentToAlpha);
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.Place", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxView.Place", RuleLog.DetailSeconds, $"ChatBoxView.Place: {place}, " +
                                                                     $"textSize={textSize}");
        }

        return place;
    }

    /// Every frame, after Place: puts the emotes where the text left room for them, and lets them move. The background
    /// is as high as the lines; <c>whole</c> fills the box, so the player sees its size while the F6 menu is open.
    internal int Arrange(float size, double seconds, bool whole)
    {
        // not the height: the text stands on the lower edge, a higher box moves nothing
        (float, float, float, int, string) arranged = (_box.sizeDelta.x, _text.fontSize, size, _rows, _text.text);
        if (_arranged != arranged)
        {
            _arranged = arranged;
            _text.lineSpacing = PanelParts.LineSpacing(size);
            _text.ForceMeshUpdate(true);
            _emotes.Arrange(size);
            _names.Arrange();
            _rowsHeight = _meter.Height(_rows);
            _newestHeight = _meter.Height(_meter.Newest()); // there is always room for the whole newest message
            float chosen = _rows > 0 ? _rowsHeight : _meter.Whole(_chosenHeight);
            _box.sizeDelta = new Vector2(_box.sizeDelta.x, Mathf.Max(chosen, _newestHeight));
        }

        float lines = _text.textInfo.characterCount > 0 ? _text.renderedHeight + Padding * 2f : 0f;
        float height = whole ? _box.sizeDelta.y : Mathf.Min(lines, _box.sizeDelta.y);
        _background.rectTransform.sizeDelta = new Vector2(0f, height);
        int shown = _emotes.Animate(seconds);
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.Arrange", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxView.Arrange", RuleLog.DetailSeconds,
                $"ChatBoxView.Arrange: emotes={shown}, background height={height:0}");
        }

        return shown;
    }

    /// Shows the gifts, donations and raids that left the box, right above its lines; an empty text shows nothing.
    internal bool Pin(string text, float emoteSize, double seconds,
        (int Background, int Names, int Support, int Raids) percent)
    {
        float top = _box.anchoredPosition.y + _background.rectTransform.sizeDelta.y;
        var over = new Rect(_box.anchoredPosition.x, top, _box.sizeDelta.x, _game.Whole().Height);
        bool shown = _pins.Show(text, over, (_text.fontSize, emoteSize), seconds, percent);
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxView.Pin", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxView.Pin", RuleLog.DetailSeconds, $"ChatBoxView.Pin: shown={shown}, over {over}");
        }

        return shown;
    }

    internal bool Destroy()
    {
        bool alive = _box != null;
        if (alive)
        {
            Object.Destroy(_canvas.gameObject);
        }

        ModLog.Verbose($"ChatBoxView.Destroy: was alive={alive}");
        return alive;
    }
}
