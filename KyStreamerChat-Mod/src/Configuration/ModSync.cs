// ModSync.cs - How strictly players and server must have the same version, and the settings the server decides.

using KydlCore.Common;
using KydlCore.ServerSync;
using KyStreamerChat.Bootstrap;

namespace KyStreamerChat.Configuration;

/// <summary>
///     How strictly players and server must have the same version (KydlCore's KyNetwork). ClientOnly: the chat box only
///     changes the screen of the player who has the mod, so nobody else on the server needs it.
/// </summary>
internal static class ModSync
{
    /// <summary>The mod's own connection to KydlCore's version check and server settings.</summary>
    internal static readonly ConfigSync Sync = KyNetwork.Register(Plugin.ModGuid, Plugin.ModName, Plugin.ModVersion,
        KyNetworkLevel.ClientOnly);
}
