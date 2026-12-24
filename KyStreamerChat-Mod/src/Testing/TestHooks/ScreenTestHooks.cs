// ScreenTestHooks.cs - test hooks that describe the game's menus around the chat.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Testing.TestHooks;

/// <summary>Test hooks that describe the game's menus around the chat, for finding out why something is not
/// seen.</summary>
internal static class ScreenTestHooks
{
    /// The chat window and everything above it, then its neighbours: canvas, size, place, components.
    [TestHook("KyStreamerChat.screen.parents")]
    private static string Parents()
    {
        var lines = new List<string>();
        for (Transform at = Chat.instance.m_chatWindow; at != null; at = at.parent)
        {
            lines.Add("UP " + Describe(at));
        }

        lines.AddRange(Chat.instance.m_chatWindow.parent.Cast<Transform>().Select(t => "BESIDE " + Describe(t)));
        lines.AddRange(Chat.instance.m_chatWindow.Cast<Transform>().Select(t => "INSIDE " + Describe(t)));
        lines.Add("OUTPUT " + Describe(Chat.instance.m_output.transform) + ", under " +
                  Chat.instance.m_output.transform.parent.name);
        lines.ForEach(l => ModLog.Info("SCREEN " + l));
        return $"{lines.Count} lines in the log";
    }

    private static string Describe(Transform at)
    {
        string parts = string.Join("+",
            at.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name));
        string text = $"{at.name} active={at.gameObject.activeInHierarchy} [{parts}] " +
            $"{Drawn(at.GetComponent<Canvas>())}; " +
                      Place(at as RectTransform);
        ModLog.Verbose($"ScreenTestHooks.Describe: {text.Length} characters, layer={at.gameObject.layer}");
        return text;
    }

    private static string Drawn(Canvas canvas)
    {
        string drawn = "no canvas";
        if (canvas != null)
        {
            drawn = $"CANVAS root={canvas.isRootCanvas}, {canvas.renderMode}, order={canvas.sortingOrder}, " +
                    $"enabled={canvas.enabled}, scale={canvas.scaleFactor}";
        }

        ModLog.Verbose($"ScreenTestHooks.Drawn: {drawn}");
        return drawn;
    }

    private static string Place(RectTransform box)
    {
        string place = "no rect";
        if (box != null)
        {
            place = $"rect={box.rect}, anchored={box.anchoredPosition}, local={box.localPosition}, " +
                    $"world={box.position}, anchors={box.anchorMin}-{box.anchorMax}, pivot={box.pivot}";
        }

        ModLog.Verbose($"ScreenTestHooks.Place: {place}");
        return place;
    }
}
