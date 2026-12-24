// ModTestHooks.cs - the DrakesTestLab hooks of the KyStreamerChat suite.

using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Features.Example.Infrastructure;
using KyStreamerChat.Presentation.Hub.Commands;
using KyStreamerChat.Presentation.Hub.Registration;

namespace KyStreamerChat.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/KyStreamerChat. A hook is a static method
///     with [TestHook("name")]; DrakesTestLab finds it by the attribute's NAME (the mod has no reference to
///     DrakesTestLab; TestHookAttribute comes from KydlCore.dll: KydlCore.Common.TestHookAttribute,
///     KydlCore\KydlCore-Mod\src\Shared\Common\TestLabSupport.cs). Names start with "KyStreamerChat." so two mods never
///     clash. Hooks call the REAL code paths (the command dispatcher, the feature registry), never a copy of a rule.
///     Only add a hook where a normal player action or a built-in check cannot reach the behaviour. Reads return short
///     values a suite compares with expect / contains / notContains / regex (NOT min / max: a `do: hook` step silently
///     ignores them, PROJECT_RULES 21 - numeric limits go into `wait until`, a `check` step or `asserts`). A hook that
///     returns false for a reason logs that reason (throttled, ModLog.IsDue): lessons\DIAGNOSTIC_LOGGING.md section 3.
/// </summary>
internal static class ModTestHooks
{
    /// Every test starts here: the player on the open arena spot 70 m from the lab start, facing +z, god mode on.
    [TestHook("KyStreamerChat.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
    [TestHook("KyStreamerChat.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// Is the feature running (FeatureRegistry state after its Enable switches)?
    [TestHook("KyStreamerChat.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }

    /// Is the example tab registered in the KY hub right now (no stale tab after the feature stops)?
    [TestHook("KyStreamerChat.exampleTab")]
    private static bool ExampleTab()
    {
        return KyHub.HasTab(Plugin.ModGuid, HubTabs.ExampleId);
    }

    /// EXAMPLE: the same path as the hub slider (dispatcher -> handler -> rules -> executor). Returns the response,
    /// e.g. "Success: clamped into range".
    [TestHook("KyStreamerChat.example.set")]
    private static string ExampleSet(double value)
    {
        if (ModInstaller.Current == null)
        {
            return "Failed: mod not installed";
        }

        return ExampleCommands.SetValue(ModInstaller.Current.Commands, (float)value).ToString();
    }

    /// EXAMPLE: the current value.
    [TestHook("KyStreamerChat.example.value")]
    private static double ExampleValue()
    {
        return ExampleFeature.Instance != null ? ExampleFeature.Instance.Value : double.NaN;
    }
}
