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
        { "kystreamerchat_box_sample", "The stream chat is shown here." },
        { "kystreamerchat_box_not_drawable", "(characters the game cannot show)" },
        { "kystreamerchat_support_subscribed", "just subscribed" },
        { "kystreamerchat_support_subscribed_months", "subscribed for {0} months" },
        { "kystreamerchat_support_member", "just became a member" },
        { "kystreamerchat_support_member_months", "is a member for {0} months" },
        { "kystreamerchat_support_gifted", "gifted {0} subscription" },
        { "kystreamerchat_support_gifteds", "gifted {0} subscriptions" },
        { "kystreamerchat_support_gifted_member", "gifted {0} membership" },
        { "kystreamerchat_support_gifted_members", "gifted {0} memberships" },
        { "kystreamerchat_support_money", "donated {0}" },
        { "kystreamerchat_support_bits", "donated {0} bits" },
        { "kystreamerchat_support_kicks", "donated {0} Kicks" },
        { "kystreamerchat_support_item", "{0}" },
        { "kystreamerchat_support_raid", "is raiding you on {1}" },
        { "kystreamerchat_support_raid_viewers", "is raiding you on {1} with {0} viewers" },
        { "kystreamerchat_tab_status", "Status" },
        { "kystreamerchat_status_chats", "Chats" },
        { "kystreamerchat_status_open", "Connected to {0}" },
        { "kystreamerchat_status_opening", "Connecting to {0}" },
        { "kystreamerchat_status_off", "Switched off" },
        { "kystreamerchat_status_no_channel", "No channel name yet" },
        { "kystreamerchat_status_bad_name", "This is not a channel name" },
        { "kystreamerchat_status_not_live", "{0} is not live, the mod looks again every minute" },
        { "kystreamerchat_status_no_chat", "The live stream of {0} has no chat" },
        { "kystreamerchat_status_no_such_channel", "There is no channel named {0}" },
        { "kystreamerchat_status_failed", "Not connected to {0}, the mod tries again: {1}" },
        { "kystreamerchat_status_emotes", "Emotes" },
        { "kystreamerchat_status_known", "Emotes ready to use" },
        { "kystreamerchat_status_new_7tv", "New 7TV emotes" },
        { "kystreamerchat_status_new_bttv", "New BTTV emotes" },
        { "kystreamerchat_status_new_ffz", "New FFZ emotes" },
        { "kystreamerchat_status_at_once", "Shown at once" },
        { "kystreamerchat_status_later", "Shown within a few minutes" },
        { "kystreamerchat_status_reload", "Reload emotes" },
        { "kystreamerchat_status_reload_note", "Loads all emotes again now, for example right after you added one." }
    };

    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
