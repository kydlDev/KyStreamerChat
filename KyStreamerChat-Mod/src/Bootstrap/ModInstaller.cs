// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Features.Emotes.Infrastructure;
using KyStreamerChat.Features.Kick.Infrastructure;
using KyStreamerChat.Features.Twitch.Infrastructure;
using KyStreamerChat.Features.YouTube.Infrastructure;

namespace KyStreamerChat.Bootstrap;

/// <summary>
///     Starts and stops the mod: its settings tab in the F6 menu and its features. How that works is KydlCore's
///     KyModInstaller, which also has what a feature needs: Commands, Clock and Trace. A new feature = one line in
///     CreateFeatures.
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    private const int SettingsPlace = 100; // the last tab

    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    /// The running installer; null before Awake and after unload.
    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override int SettingsOrder => SettingsPlace;

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        var log = new ChatLog(); // every platform writes into it, the chat box shows it
        var twitch = new TwitchFeature(log, Clock);
        var youTube = new YouTubeFeature(log, Clock);
        var kick = new KickFeature(log, Clock);
        var emotes = new EmoteFeature(new EmoteBook(), Clock, new PlatformFeature[] { twitch, youTube, kick });
        IFeature[] features = { new ChatBoxFeature(log, Clock, emotes), twitch, youTube, kick, emotes };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }
}
