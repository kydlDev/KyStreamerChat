// StatusPage.cs - the Status page in the F6 menu.

using System.Globalization;
using System.Linq;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.Emotes.Infrastructure;

namespace KyStreamerChat.Presentation.Hub;

/// <summary>
///     The Status page in the F6 menu: whether every chat is connected, how many emotes are ready, and a button that
///     loads the emotes again. KydlCore draws it and asks for it every 2 seconds while it is shown.
/// </summary>
internal static class StatusPage
{
    internal const string TabId = "status";
    private const int Place = 10; // before the settings

    internal static bool Shown => KyHub.HasTab(Plugin.ModGuid, TabId);

    internal static bool Add()
    {
        KyTab tab = KyHub.AddPage(Plugin.ModGuid, TabId, Loc.T("kystreamerchat_tab_status"), Build, Place);
        ModLog.Verbose($"StatusPage.Add: added={tab != null}");
        return tab != null;
    }

    internal static bool Remove()
    {
        bool removed = KyHub.RemoveTab(Plugin.ModGuid, TabId);
        ModLog.Verbose($"StatusPage.Remove: removed={removed}, still there={Shown}");
        return !Shown;
    }

    internal static KyPage Build()
    {
        EmoteFeature emotes = EmoteFeature.Instance;
        var page = new KyPage();
        KySection chats = page.Section(Loc.T("kystreamerchat_status_chats"));
        foreach (PlatformFeature chat in emotes.Platforms)
        {
            chats.Value(chat.Platform.ToString(), chat.ForPlayer);
        }

        KySection pictures = page.Section(Loc.T("kystreamerchat_status_emotes"));
        if (emotes.IsEnabled())
        {
            pictures.Value(Loc.T("kystreamerchat_status_known"),
                emotes.Book.Count.ToString(CultureInfo.InvariantCulture));
            pictures.Value(Loc.T("kystreamerchat_status_new_7tv"), When(emotes.HearsSevenTv));
            pictures.Value(Loc.T("kystreamerchat_status_new_bttv"), When(emotes.HearsBttv));
            pictures.Value(Loc.T("kystreamerchat_status_new_ffz"), When(false));
            pictures.Button(Loc.T("kystreamerchat_status_reload"), Reload);
            pictures.Note(Loc.T("kystreamerchat_status_reload_note"));
        }
        else
        {
            pictures.Note(Loc.T("kystreamerchat_status_off"));
        }

        page.State = string.Join("|", emotes.Platforms.Select(p => p.ForPlayer)) +
                     $"|{emotes.IsEnabled()}|{emotes.Status}";
        ModLog.Verbose($"StatusPage.Build: {page.State}");
        return page;
    }

    private static string When(bool atOnce)
    {
        string text = Loc.T(atOnce ? "kystreamerchat_status_at_once" : "kystreamerchat_status_later");
        ModLog.Verbose($"StatusPage.When: returns '{text}'");
        return text;
    }

    private static void Reload()
    {
        int loading = EmoteFeature.Instance.Reload();
        ModLog.Info($"Emotes: all lists are loaded again ({loading})");
    }
}
