// GameChatPlace.cs - where the game's own chat is on the screen, and whether the player types in it.

using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Integrations.Harmony;
using TMPro;
using UnityEngine;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     Where the game's own chat is on the screen, in the units of the game's menus, and whether the player types in
///     it.
/// </summary>
internal sealed class GameChatPlace
{
    private readonly TMP_InputField _input;
    private readonly Canvas _scale;
    private readonly RectTransform _text;

    internal GameChatPlace(Chat chat)
    {
        _text = chat.m_output.rectTransform;
        _scale = chat.GetComponent<Canvas>(); // the window's own canvas is off while the window is closed
        _input = GameChatInput.Of(chat);
        ModLog.Verbose($"GameChatPlace: scale={Scale}, chat {Rect()}, screen {Whole()}");
    }

    /// False once the game destroyed it (the world was left).
    internal bool Alive => _text != null;

    /// The GUI scale of the game's settings.
    internal float Scale => _scale.scaleFactor;

    /// The player has the line of the game's chat open. The game opens it a frame before it takes the keyboard.
    internal bool Typing => _input != null && _input.gameObject.activeSelf;

    /// Where the game writes its chat: its text sits in a frame that hangs on an edge of the screen.
    internal BoxRect Rect()
    {
        var frame = (RectTransform)_text.parent;
        BoxRect screen = Whole();
        Rect rect = _text.rect;
        float x = frame.anchorMin.x * screen.Width + frame.anchoredPosition.x + _text.localPosition.x + rect.xMin;
        float y = frame.anchorMin.y * screen.Height + frame.anchoredPosition.y + _text.localPosition.y + rect.yMin;
        if (RuleLog.IsOn() && ModLog.IsDue("GameChatPlace.Rect", RuleLog.DetailSeconds))
        {
            ModLog.Every("GameChatPlace.Rect", RuleLog.DetailSeconds,
                $"GameChatPlace.Rect: at {x:0}, {y:0}, size {rect.size}, frame at {frame.anchoredPosition}");
        }

        return new BoxRect(x, y, rect.width, rect.height);
    }

    /// The whole screen: pixels divided by the GUI scale.
    internal BoxRect Whole()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("GameChatPlace.Whole", RuleLog.DetailSeconds))
        {
            ModLog.Every("GameChatPlace.Whole", RuleLog.DetailSeconds,
                $"GameChatPlace.Whole: {Screen.width} x {Screen.height}, scale={Scale}");
        }

        return new BoxRect(0f, 0f, Screen.width / Scale, Screen.height / Scale);
    }
}
