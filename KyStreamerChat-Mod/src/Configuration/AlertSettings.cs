// AlertSettings.cs - the settings donations and raids each have for themselves.

using BepInEx.Configuration;

namespace KyStreamerChat.Configuration;

/// <summary>The settings donations and raids each have for themselves (user, 2026-12-25: they are not mixed).</summary>
internal sealed class AlertSettings
{
    /// Are they shown at all?
    internal ConfigEntry<bool> Show { get; set; }

    /// How strong the strip behind them is, in percent.
    internal ConfigEntry<int> Highlight { get; set; }

    internal ConfigEntry<bool> Pin { get; set; }
    internal ConfigEntry<int> PinSeconds { get; set; }

    /// How long they stay pinned after they arrived; 0 = not at all.
    internal int PinnedFor => Pin.Value ? PinSeconds.Value : 0;
}
