// GameChatLinePatch.cs - hands every new line of the game's chat to the chat box.

using HarmonyLib;
using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Infrastructure;

namespace KyStreamerChat.Integrations.Harmony;

/// <summary>
///     Hands every new line of the game's chat to the chat box, which shows it in the Tabs layout. The console is a
///     Terminal too, its lines are not for the box (Valheim 1.0.32).
/// </summary>
[HarmonyPatch(typeof(Terminal), nameof(Terminal.AddString), typeof(string))]
internal static class GameChatLinePatch
{
    internal static void Postfix(Terminal __instance, string text)
    {
        if (__instance is Chat && ChatBoxFeature.Instance != null)
        {
            ChatBoxFeature.Instance.AddGameLine(text ?? "");
        }

        if (RuleLog.IsOn() && ModLog.IsDue("GameChatLinePatch.Postfix", RuleLog.DetailSeconds))
        {
            ModLog.Every("GameChatLinePatch.Postfix", RuleLog.DetailSeconds,
                $"GameChatLinePatch.Postfix: {__instance.GetType().Name}, length={text?.Length ?? 0}");
        }
    }
}
