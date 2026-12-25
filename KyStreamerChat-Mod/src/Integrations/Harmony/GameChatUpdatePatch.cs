// GameChatUpdatePatch.cs - lets the chat box work right after the game updated its own chat.

using HarmonyLib;
using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Infrastructure;

namespace KyStreamerChat.Integrations.Harmony;

/// <summary>Lets the chat box work right after the game updated its own chat window (Valheim 1.0.32).</summary>
[HarmonyPatch(typeof(Chat), nameof(Chat.Update))]
internal static class GameChatUpdatePatch
{
    internal static void Postfix(Chat __instance)
    {
        bool shown = ChatBoxFeature.Instance != null && ChatBoxFeature.Instance.AfterGameChat(__instance);
        if (RuleLog.IsOn() && ModLog.IsDue("GameChatUpdatePatch.Postfix", RuleLog.DetailSeconds))
        {
            ModLog.Every("GameChatUpdatePatch.Postfix", RuleLog.DetailSeconds, $"GameChatUpdatePatch.Postfix: box " +
                                                                               $"shown={shown}");
        }
    }
}
