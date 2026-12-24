// UiText.cs - the mod's player-facing English texts, shared by the game and the Unity preview.

using System.Collections.Generic;

namespace KyStreamerChat.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with
///     "kystreamerchat_" so it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "kystreamerchat_menu_title", "KyStreamerChat" },
        { "kystreamerchat_menu_footer", "Esc to close" },
        { "kystreamerchat_tab_example", "Example" },
        { "kystreamerchat_tab_example_section", "Example" },
        {
            "kystreamerchat_tab_example_note", "This is the starting tab of the mod in the KY hub (F6). Replace its " +
                                              "content in ExampleTabView."
        },
        { "kystreamerchat_tab_example_slider", "Example value" }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
