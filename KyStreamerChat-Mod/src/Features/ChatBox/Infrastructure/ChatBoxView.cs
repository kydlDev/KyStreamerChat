// ChatBoxView.cs - the chat box on the screen: a text over the game that never takes a click.

using System.Reflection;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     The chat box on the screen. It uses the font of the game's own chat and sits beside that chat's window. It only
///     shows: nothing in it can be hit by the mouse, so every click goes to the game.
/// </summary>
internal sealed class ChatBoxView
{
    private const float LeastSide = 40f;
    private const float Padding = 6f;
    private const float PercentToAlpha = 0.01f;

    // an emote up to this height (in text sizes) fits on a line without more space between the lines
    private const float RoomyLine = 1.2f;
    private const float HundredthsOfText = 100f;

    // read by name: its own type lives in a game DLL the mods do not reference
    private static readonly FieldInfo InputField = typeof(Terminal).GetField("m_input",
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private readonly Image _background;
    private readonly RectTransform _box;
    private readonly RectTransform _canvas;
    private readonly Vector3[] _corners = new Vector3[4];
    private readonly EmoteLayer _emotes;
    private readonly RectTransform _gameWindow;
    private readonly CanvasGroup _group;
    private readonly TMP_InputField _input;
    private readonly TextMeshProUGUI _text;
    private (Vector2, float, float, string) _arranged;

    internal ChatBoxView(Chat chat, EmotePictures pictures)
    {
        _gameWindow = chat.m_chatWindow;
        _canvas = (RectTransform)_gameWindow.GetComponentInParent<Canvas>(true).rootCanvas.transform;
        _input = InputField?.GetValue(chat) as TMP_InputField;
        var root = new GameObject("KyStreamerChat box", typeof(RectTransform), typeof(CanvasGroup), typeof(Image),
            typeof(RectMask2D));
        _box = (RectTransform)root.transform;
        _box.SetParent(_gameWindow.parent, false);
        _box.SetAsFirstSibling(); // the game's own windows stay in front
        _box.pivot = Vector2.zero;
        _group = root.GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;
        _background = root.GetComponent<Image>();
        _background.raycastTarget = false;
        _text = AddText(_box, chat.m_output);
        _emotes = new EmoteLayer(_text, pictures);
        ModLog.Verbose($"ChatBoxView: made beside {_gameWindow.name}, parent={_gameWindow.parent.name}, " +
                       $"input={(_input == null ? "<none>" : _input.name)}, font={_text.font.name}, game chat " +
                       $"{GameRect()}, screen {ScreenRect()}");
    }

    /// False once the game destroyed it (the world was left).
    internal bool Alive => _box != null && _gameWindow != null;

    /// Nothing in the box can be hit by the mouse (a test checks it in the game).
    internal bool ClickThrough => !_group.blocksRaycasts && !_group.interactable && !_background.raycastTarget &&
                                  !_text.raycastTarget;

    /// The player has the line of the game's chat open. The game opens it a frame before it takes the keyboard.
    internal bool Typing => _input != null && _input.gameObject.activeSelf;

    internal string Text => _text.text;
    internal int Emotes => _emotes.Count;
    internal float Alpha => _box.gameObject.activeSelf ? _group.alpha : 0f;

    /// Really to be seen: shown, big enough for a line, with text in it, and inside the screen.
    internal bool OnScreen => Alpha > 0f && _box.rect.width >= LeastSide && _box.rect.height >= LeastSide &&
                              _text.textInfo.characterCount > 0 &&
                              RectTransformUtility.RectangleContainsScreenPoint(_canvas, _box.position, null);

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
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.SetAlpha", RuleLog.DetailSeconds, $"ChatBoxView.SetAlpha: alpha={alpha:0.00}");
        }
        return _box.gameObject.activeSelf == visible;
    }

    /// Puts the box where the player wants it. Returns the place on the screen.
    internal BoxRect Place(bool above, BoxWishes wishes, int textSize, int backgroundPercent)
    {
        BoxRect place = BoxRules.Place(GameRect(), ScreenRect(), above, wishes);
        _box.sizeDelta = new Vector2(place.Width, place.Height);
        _box.localPosition = new Vector3(place.X, place.Y, 0f);
        _text.fontSize = textSize;
        _background.color = new Color(0f, 0f, 0f, backgroundPercent * PercentToAlpha);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.Place", RuleLog.DetailSeconds, $"ChatBoxView.Place: {place}, " +
                $"textSize={textSize}");
        }
        return place;
    }

    /// Every frame, after Place: puts the emotes where the text left room for them, and lets them move.
    internal int ShowEmotes(float size, double seconds)
    {
        (Vector2, float, float, string) arranged = (_box.sizeDelta, _text.fontSize, size, _text.text);
        if (_arranged != arranged)
        {
            _arranged = arranged;
            _text.lineSpacing = Mathf.Max(0f, size - RoomyLine) * HundredthsOfText;
            _text.ForceMeshUpdate(true);
            _emotes.Arrange(size);
        }

        int shown = _emotes.Animate(seconds);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.ShowEmotes", RuleLog.DetailSeconds, $"ChatBoxView.ShowEmotes: shown={shown}");
        }

        return shown;
    }

    internal bool Destroy()
    {
        bool alive = _box != null;
        if (alive)
        {
            Object.Destroy(_box.gameObject);
        }

        ModLog.Verbose($"ChatBoxView.Destroy: was alive={alive}");
        return alive;
    }

    private static TextMeshProUGUI AddText(RectTransform box, TextMeshProUGUI gameText)
    {
        TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform area = text.rectTransform;
        area.SetParent(box, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(Padding, Padding);
        area.offsetMax = new Vector2(-Padding, -Padding);
        text.font = gameText.font;
        text.fontSharedMaterial = gameText.fontSharedMaterial;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.BottomLeft; // the newest line is at the bottom, old ones leave at the top
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        ModLog.Verbose($"ChatBoxView.AddText: material={text.fontSharedMaterial.name}, size={gameText.fontSize}");
        return text;
    }

    private BoxRect GameRect()
    {
        Rect rect = _gameWindow.rect;
        Vector3 at = _gameWindow.localPosition;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.GameRect", RuleLog.DetailSeconds, $"ChatBoxView.GameRect: at={at}, rect={rect}");
        }
        return new BoxRect(at.x + rect.xMin, at.y + rect.yMin, rect.width, rect.height);
    }

    // the parent of the chat window has no size of its own, so the whole canvas is measured in the parent's units
    private BoxRect ScreenRect()
    {
        _canvas.GetWorldCorners(_corners);
        Vector3 low = _gameWindow.parent.InverseTransformPoint(_corners[0]);
        Vector3 high = _gameWindow.parent.InverseTransformPoint(_corners[2]);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxView.ScreenRect", RuleLog.DetailSeconds, $"ChatBoxView.ScreenRect: {low} to {high}");
        }

        return new BoxRect(low.x, low.y, high.x - low.x, high.y - low.y);
    }
}
