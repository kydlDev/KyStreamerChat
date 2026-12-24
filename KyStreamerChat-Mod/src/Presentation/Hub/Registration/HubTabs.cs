// HubTabs.cs - what this mod declares to the KydlCore KY hub (F6).

using System;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Ui;

namespace KyStreamerChat.Presentation.Hub.Registration;

/// <summary>
///     What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its page here, KydlCore draws it. There
///     is NO menu key, window or input lock in this mod: KydlCore owns them. Row 1 of the hub shows this mod, row 2 its
///     tabs. The title and the settings tab come from ModInstaller; a feature's own tab is added by its Start and
///     removed by its Stop (FeatureRegistry), so a feature that is switched off leaves no stale tab behind. What a tab
///     DRAWS is a view in the Unity project (KyStreamerChat-Unity/Assets/KyStreamerChat_UI/Runtime); what it SHOWS
///     (values, callbacks) comes from src/Presentation/Hub/ViewModels.
/// </summary>
internal static class HubTabs
{
    internal const string ExampleId = "example";

    /// The example feature's tab (its Start). `page` builds the view model each time the tab is opened. Expected
    /// outcome: the tab is registered.
    internal static bool AddExampleTab(Func<ExamplePage> page)
    {
        KyTab tab = KyHub.AddTab(Plugin.ModGuid, ExampleId, Loc.T("kystreamerchat_tab_example"),
            () => ExampleTabView.Build(k => Loc.T(k), page()));
        ModLog.Verbose("HubTabs: example tab " + (tab != null ? "registered" : "FAILED"));
        return tab != null;
    }

    /// The example feature's Stop. Expected outcome: the tab is gone (true also when it was never there).
    internal static bool RemoveExampleTab()
    {
        bool removed = RemoveTab(ExampleId);
        ModLog.Verbose($"HubTabs.RemoveExampleTab: returns {removed} - tab={ExampleId}");
        return removed;
    }

    private static bool RemoveTab(string id)
    {
        bool removed = KyHub.RemoveTab(Plugin.ModGuid, id);
        bool gone = !KyHub.HasTab(Plugin.ModGuid, id);
        ModLog.Verbose("HubTabs: tab '" + id + "' " + (removed
            ? "removed"
            : "was not registered") + (gone ? "" : " - STILL THERE"));
        return gone;
    }
}
