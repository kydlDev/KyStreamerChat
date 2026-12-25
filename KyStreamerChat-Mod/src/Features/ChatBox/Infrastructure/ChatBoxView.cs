// ChatBoxView.cs - the chat box on the screen: a text over the game that never takes a click.

using System.Reflection;
using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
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
    private const float Edge = 2f;
    private const float LeastRow = 20f;
    private const float Padding = PanelParts.Padding;
    private const float PercentToAlpha = PanelParts.PercentToAlpha;
    private const float HundredthsOfText = 100f;
    private const int RowsBeforePlaced = 50;
    private const char NewLine = '\n';

    // read by name: its own type lives in a game DLL the mods do not reference
    private static readonly FieldInfo InputField = typeof(Terminal).GetField("m_input",
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private readonly Image _background;
    private readonly RectTransform _box;
    private readonly Canvas _canvas;
    private readonly EmoteLayer _emotes;
    private readonly Canvas _gameScale;
    private readonly RectTransform _gameText;
    private readonly CanvasGroup _group;
    private readonly TMP_InputField _input;
    private readonly NameLayer _names;
    private readonly PinnedView _pins;
    private readonly TextMeshProUGUI _text;
    private readonly WritableText _writable;
    private (float, float, float, int, string) _arranged;
    private float _height;
    private float _newestHeight;
    private int _rows;
    private float _rowsHeight;

    internal ChatBoxView(Chat chat, EmotePictures pictures)
    {
        _gameText = chat.m_output.rectTransform;
        _gameScale = chat.GetComponent<Canvas>(); // the window's own canvas is off while the window is closed
        _input = InputField?.GetValue(chat) as TMP_InputField;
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
        _writable = new WritableText(character => Missing(character) == 0);
        _names = new NameLayer(_text);
        _emotes = new EmoteLayer(_text, pictures);
        _pins = new PinnedView(_canvas, chat.m_output, pictures);
        ModLog.Verbose($"ChatBoxView: made, order={_canvas.sortingOrder}, scale={_gameScale.scaleFactor}, " +
                       $"input={(_input == null ? "<none>" : _input.name)}, font={_text.font.name}, game chat " +
                       $"{GameRect()}, screen {ScreenRect()}");
    }

    /// False once the game destroyed it (the world was left).
    internal bool Alive => _box != null && _gameText != null;

    /// Nothing in the box can be hit by the mouse (a test checks it in the game).
    internal bool ClickThrough => !_group.blocksRaycasts && !_group.interactable && !_background.raycastTarget &&
                                  !_text.raycastTarget && _pins.ClickThrough &&
                                  _canvas.GetComponent<GraphicRaycaster>() == null;

    /// The player has the line of the game's chat open. The game opens it a frame before it takes the keyboard.
    internal bool Typing => _input != null && _input.gameObject.activeSelf;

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
            int fit = _height > 0f ? Mathf.CeilToInt(_height / OneRow()) : RowsBeforePlaced;
            return _rows > 0 ? _rows : fit;
        }
    }

    internal float Alpha => _box.gameObject.activeSelf ? _group.alpha : 0f;

    /// Really to be seen: drawn by a canvas, big enough for a line, with text in it, and inside the screen.
    internal bool OnScreen => Alpha > 0f && _canvas.isActiveAndEnabled && _box.rect.width >= LeastSide &&
                              _box.rect.height >= LeastRow && _text.textInfo.characterCount > 0 &&
                              _box.anchoredPosition.x < ScreenRect().Width &&
                              _box.anchoredPosition.y < ScreenRect().Height;

    /// The text without the characters the font of the game cannot draw.
    internal string Writable(string text)
    {
        string writable = _writable.Keep(text);
        if (RuleLog.IsOn())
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
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.Missing", RuleLog.StatusSeconds,
                $"ChatBoxView.Missing: {count} of {text.Length} characters");
        }

        return count;
    }

    internal bool SetText(string text)
    {
        _text.text = text;
        if (RuleLog.IsOn())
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
        if (RuleLog.IsOn())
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
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.SetRows", RuleLog.DetailSeconds, $"ChatBoxView.SetRows: {rows}, new={changed}");
        }

        return changed;
    }

    /// Puts the box where the player wants it. Returns the place on the screen.
    internal BoxRect Place(bool above, BoxWishes wishes, int textSize,
        (int Background, int Names, int Mentions, int Support, int Raids) percent)
    {
        _canvas.scaleFactor = _gameScale.scaleFactor; // follows the GUI scale of the game's settings
        wishes.RowsHeight = _rows > 0 ? _rowsHeight : 0f;
        wishes.LeastHeight = _newestHeight;
        BoxRect place = BoxRules.Place(GameRect(), ScreenRect(), above, wishes);
        _height = place.Height;
        _box.sizeDelta = new Vector2(place.Width, _rows > 0 ? _height : WholeRows(_height));
        _box.anchoredPosition = new Vector2(place.X, place.Y);
        _text.fontSize = textSize;
        _background.color = new Color(Grey, Grey, Grey, percent.Background * PercentToAlpha);
        _names.SetAlpha(percent.Names * PercentToAlpha, percent.Mentions * PercentToAlpha,
            percent.Support * PercentToAlpha, percent.Raids * PercentToAlpha);
        if (RuleLog.IsOn())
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
            _rowsHeight = RowsHeight(_rows);
            _newestHeight = RowsHeight(NewestRows());
            float chosen = _rows > 0 ? _rowsHeight : WholeRows(_height);
            _box.sizeDelta = new Vector2(_box.sizeDelta.x, Mathf.Max(chosen, _newestHeight));
        }

        float lines = _text.textInfo.characterCount > 0 ? _text.renderedHeight + Padding * 2f : 0f;
        float height = whole ? _box.sizeDelta.y : Mathf.Min(lines, _box.sizeDelta.y);
        _background.rectTransform.sizeDelta = new Vector2(0f, height);
        int shown = _emotes.Animate(seconds);
        if (RuleLog.IsOn())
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
        var over = new Rect(_box.anchoredPosition.x, top, _box.sizeDelta.x, ScreenRect().Height);
        bool shown = _pins.Show(text, over, (_text.fontSize, emoteSize), seconds, percent);
        if (RuleLog.IsOn())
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

    // a long message takes several rows; the box always has room for the whole newest one
    private int NewestRows()
    {
        TMP_TextInfo info = _text.textInfo;
        int first = info.characterCount - 1;
        while (first > 0 && info.characterInfo[first - 1].character != NewLine)
        {
            first--;
        }

        int rows = first < 0 ? 0 : info.lineCount - info.characterInfo[first].lineNumber;
        ModLog.Verbose($"ChatBoxView.NewestRows: {rows} of {info.lineCount}");
        return rows;
    }

    // the height that shows the newest rows and nothing of the one above; empty rows count with the height of the font
    private float RowsHeight(int rows)
    {
        TMP_TextInfo info = _text.textInfo;
        float size = _text.fontSize;
        float row = OneRow();
        int written = info.characterCount > 0 ? Mathf.Min(rows, info.lineCount) : 0;
        float height = (rows - written) * row + Padding + Edge;
        if (written > 0)
        {
            height += info.lineInfo[info.lineCount - written].baseline + NameLayer.Above * size -
                      info.lineInfo[info.lineCount - 1].descender;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.RowsHeight", RuleLog.DetailSeconds,
                $"ChatBoxView.RowsHeight: rows={rows}, written={written}, one row={row:0.0}, all={height:0}");
        }

        return height;
    }

    private float OneRow()
    {
        FaceInfo face = _text.font.faceInfo;
        float height = face.lineHeight / face.pointSize * face.scale + _text.lineSpacing / HundredthsOfText;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.OneRow", RuleLog.DetailSeconds,
                $"ChatBoxView.OneRow: {height:0.00} times the text size {_text.fontSize}");
        }

        return _text.fontSize * height;
    }

    // a height the player chose in percent rarely fits the rows: the one that would be cut in half is left out
    private float WholeRows(float height)
    {
        int lines = _text.textInfo.characterCount > 0 ? _text.textInfo.lineCount : 0;
        int rows = 0;
        while (rows < lines && RowsHeight(rows + 1) <= height)
        {
            rows++;
        }

        bool cut = rows > 0 && rows < lines;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.WholeRows", RuleLog.DetailSeconds,
                $"ChatBoxView.WholeRows: {rows} of {lines} rows in {height:0}");
        }

        return cut ? RowsHeight(rows) : height;
    }

    // where the game writes its chat: its text sits in a frame that hangs on an edge of the screen
    private BoxRect GameRect()
    {
        var frame = (RectTransform)_gameText.parent;
        BoxRect screen = ScreenRect();
        Rect rect = _gameText.rect;
        float x = frame.anchorMin.x * screen.Width + frame.anchoredPosition.x + _gameText.localPosition.x + rect.xMin;
        float y = frame.anchorMin.y * screen.Height + frame.anchoredPosition.y + _gameText.localPosition.y + rect.yMin;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.GameRect", RuleLog.DetailSeconds,
                $"ChatBoxView.GameRect: at {x:0}, {y:0}, size {rect.size}, frame at {frame.anchoredPosition}");
        }

        return new BoxRect(x, y, rect.width, rect.height);
    }

    // in the units of the game's menus: pixels divided by the GUI scale
    private BoxRect ScreenRect()
    {
        float scale = _gameScale.scaleFactor;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.ScreenRect", RuleLog.DetailSeconds,
                $"ChatBoxView.ScreenRect: {Screen.width} x {Screen.height}, scale={scale}");
        }

        return new BoxRect(0f, 0f, Screen.width / scale, Screen.height / scale);
    }
}
