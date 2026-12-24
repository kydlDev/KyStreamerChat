// ChatEventKind.cs - what something a platform sent means for the mod.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>What something a platform sent means for the mod.</summary>
internal enum ChatEventKind
{
    /// Nothing the mod uses.
    Other,

    /// A viewer wrote something.
    Message,

    /// A moderator deleted one message.
    MessageDeleted,

    /// A viewer was banned or timed out.
    UserCleared,

    /// The whole chat was cleared.
    ChatCleared,

    /// The channel was joined; the event carries its id.
    Joined,

    /// The platform asks whether the connection is alive.
    Ping,

    /// The platform will close the connection and asks for a new one.
    Reconnect
}
