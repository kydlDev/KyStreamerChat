// InGameTests.cs - the in-game tests Kydl.GameProbe runs at the main menu and in a world.

using KydlCore.Common;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Configuration;

namespace KyStreamerChat.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`). Startup_* run when the main menu is reached; World_* run 5 s after a world is loaded; both again
///     on GameProbe's RetestKey (PageDown). Each method: static, no parameters, returns a text starting with PASS /
///     FAIL / SKIP and the detail with numbers + units, e.g. "FAIL: coil radius 0.900 m, expected 0.180 m". null or an
///     exception counts as FAIL. Results land in the session report. Keep them cheap and read-only: they also run in
///     players' games when GameProbe is installed there (it never is for players).
/// </summary>
internal static class InGameTests
{
    private const string CoreGuid = "com.kydldev.KydlCore";

    /// The player config is bound and the mod is switched on.
    internal static string Startup_ConfigBound()
    {
        return TestLabSupport.ConfigBound(ModSettings.EnableMod, ModSettings.DebugLog);
    }

    /// The mod was started and holds its features (each started per its Enable switch).
    internal static string Startup_FeaturesInstalled()
    {
        return TestLabSupport.FeaturesInstalled(ModInstaller.Current);
    }

    /// KydlCore is loaded: it owns the F6 menu with this mod's tabs.
    internal static string Startup_CoreLoaded()
    {
        return TestLabSupport.PluginLoaded(CoreGuid);
    }

    /// The local player exists once a world is loaded. Add the mod's own World_ checks below it.
    internal static string World_PlayerPresent()
    {
        return TestLabSupport.PlayerPresent();
    }
}
