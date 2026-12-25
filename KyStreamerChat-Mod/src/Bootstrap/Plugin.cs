// Plugin.cs - the BepInEx entry point of KyStreamerChat (log, config, texts, features, Harmony).

using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Configuration;
using KyStreamerChat.Core;
using KyStreamerChat.Ui;
using UnityEngine;

// the assembly carries the mod version (Sonar S3904); a test keeps ModVersion = manifest.json
[assembly: AssemblyVersion(Plugin.ModVersion)]

namespace KyStreamerChat.Bootstrap;

/// <summary>
///     KyStreamerChat: shows a streamer's Twitch, YouTube and Kick chat in the game. Entry point. Order in Awake
///     matters: log first, then the config (player settings), then text, then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore (T-070): BepInEx loads KydlCore first and refuses to load this mod without it (or with an
// older one). The version here = the KydlCore version in manifest.json (a test checks it). Raise both together when the
// mod needs a newer KydlCore.
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Network compatibility (exact version on every player) comes from KydlCore's ServerSync, see ModSync.cs.
public sealed class Plugin : BaseUnityPlugin
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.KyStreamerChat";
    internal const string ModName = "KyStreamerChat";
    internal const string ModVersion = "1.0.0";
    internal const string BundleName = "kystreamerchat";

    private DeferredLog _backgroundLog;
    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        // the pure code logs through ModLog (PROJECT_RULES 8)
        _backgroundLog = new DeferredLog(ModLog.Verbose);
        RuleLog.Connect(_backgroundLog.Write, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        ModSettings.Bind(Config);
        // the version check, and every admin-only setting is decided by the server
        int shared = KyNetwork.ShareAdminOnly(ModSync.Sync, Config);
        Loc.Register(UiText.En); // Ui. = KyStreamerChat.Ui (the Unity project's views and texts, linked into the mod)

        Bundle = KyBundles.Load(BundleName);
        // patches live in src/Integrations/Harmony; one that fails is logged with what the player will miss
        KyPatches.ApplyAll(new Harmony(ModGuid), "parts of the mod do not work");
        // from Install on KydlCore watches the config (also a file saved outside the game) and switches the features:
        // no Update, watcher or listener here
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        // after the LAST Bind: the F6 / F1 texts of every setting come from English.json (KydlCore 1.3.0); the .cfg is
        // never edited
        KyConfigText.Register(Config);
        ChoiceTexts.Register(Config);
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag +
                       ", " + shared + " server setting(s), installer " + (installed ? "ok" : "had failures") + ")");
    }

    private void Update()
    {
        int written = _backgroundLog.Flush();
        if (RuleLog.IsOn() && ModLog.IsDue("Plugin.Update", RuleLog.DetailSeconds))
        {
            ModLog.Every("Plugin.Update", RuleLog.DetailSeconds, $"Plugin.Update: background lines={written}");
        }
    }

    private void OnDestroy()
    {
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        ModLog.Verbose($"Plugin: destroyed, installer gone={_installer == null}");
    }
}
