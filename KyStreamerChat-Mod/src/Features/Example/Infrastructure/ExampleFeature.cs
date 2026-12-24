// ExampleFeature.cs - the example feature: its gate, its hub tab and its command handler.

using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KyStreamerChat.Configuration;
using KyStreamerChat.Features.Example.Application;
using KyStreamerChat.Features.Example.Domain;
using KyStreamerChat.Features.Example.Execution;
using KyStreamerChat.Presentation.Hub.Registration;
using KyStreamerChat.Presentation.Hub.ViewModels;

namespace KyStreamerChat.Features.Example.Infrastructure;

/// <summary>
///     EXAMPLE feature (template; replace / rename). The adapter: wires the handler + executor once, owns the game-side
///     state, and on Start / Stop adds / removes everything it contributes (here: its KY hub tab). Gate: Enable Mod
///     only (a mod with several features gives each one its own [General] Enable &lt;Feature&gt; and passes it to
///     ModSettings.FeatureOn).
/// </summary>
internal sealed class ExampleFeature : IFeature
{
    internal const string FeatureId = "example";
    private readonly KyModInstaller _mod;

    internal ExampleFeature(KyModInstaller mod)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExampleFeature.ExampleFeature(mod={RuleLog.Shown(mod)})");
        }

        _mod = mod;
        var executor = new ExampleValueExecutor(new LocalOwnership(), SetValue); // method group bound once
        mod.Commands.Register(new SetExampleValueHandler(executor, mod.Trace));
        Instance = this;
    }

    /// The current example value (state of this feature). Test hooks read it.
    internal float Value { get; private set; } = ExampleRules.Default;

    internal static ExampleFeature Instance { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(null);
        if (RuleLog.IsOn() && ModLog.IsDue("ExampleFeature.IsEnabled", RuleLog.DetailSeconds))
        {
            ModLog.Every("ExampleFeature.IsEnabled", RuleLog.DetailSeconds,
                $"ExampleFeature.IsEnabled: returns {enabled}");
        }

        return enabled;
    }

    public bool Start()
    {
        bool tab = HubTabs.AddExampleTab(() => ExamplePageModel.Build(this, _mod.Commands));
        ModLog.State("example feature", "stopped", "started", "value " + Value + ", hub tab added " + tab);
        return tab;
    }

    public bool Stop()
    {
        bool gone = HubTabs.RemoveExampleTab();
        ModLog.State("example feature", "started", "stopped", "hub tab removed " + gone);
        return gone;
    }

    // PROJECT_RULES 28: a state change is written with ModLog.State (old, new, why); it goes to the debug log AND to
    // KydlCore's flight recorder, whose dump after a failure shows it even with the debug log off. A choice is
    // ModLog.Decision(what, outcome, inputs); per-frame code writes ModLog.Every(key, seconds, status); a creature the
    // mod drives is tracked with FlightRecorder.Track(creature, label, () => state).
    private void SetValue(float value)
    {
        ModLog.State("example value", Value.ToString("0.##"), value.ToString("0.##"), "SetExampleValue command, " +
            "owner checked");
        Value = value;
    }
}
