// GameChatInput.cs - finds the line of the game's chat in which the player types.

using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using TMPro;

namespace KyStreamerChat.Integrations.Harmony;

/// <summary>
///     Finds the line of the game's chat in which the player types (Valheim 1.0.32). By name: its own type lives in a
///     game DLL the mods do not reference.
/// </summary>
internal static class GameChatInput
{
    private static readonly FieldInfo Input = AccessTools.Field(typeof(Terminal), "m_input");

    /// Null when a new version of the game has no such line any more.
    internal static TMP_InputField Of(Terminal chat)
    {
        var line = Input?.GetValue(chat) as TMP_InputField;
        ModLog.Verbose($"GameChatInput.Of: returns {(line == null ? "<none>" : line.name)}");
        return line;
    }
}
