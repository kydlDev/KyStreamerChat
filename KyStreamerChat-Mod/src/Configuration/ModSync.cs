// ModSync.cs - How strictly players and server must have the same version, and the settings the server decides.

using KydlCore.Common;
using KydlCore.ServerSync;
using KyStreamerChat.Bootstrap;

namespace KyStreamerChat.Configuration;

/// <summary>
///     How strictly players and server must have the same version, and the settings the server decides (KydlCore's
///     KyNetwork). EveryoneMustHave: every player on a server needs this mod in exactly this version. A mod that only
///     changes the player's own game uses KyNetworkLevel.ClientOnly. One setting: KyNetwork.Share(ModSync.Sync, entry);
///     every setting tagged IsAdminOnly is shared in Plugin.Awake.
/// </summary>
internal static class ModSync
{
    /// <summary>The mod's own connection to KydlCore's version check and server settings.</summary>
    internal static readonly ConfigSync Sync = KyNetwork.Register(Plugin.ModGuid, Plugin.ModName, Plugin.ModVersion,
        KyNetworkLevel.EveryoneMustHave);
}
