// TwitchEventKind.cs - what a line of the Twitch chat connection means for the mod.

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>What a line of the Twitch chat connection means for the mod.</summary>
internal enum TwitchEventKind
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

    /// Twitch asks whether the connection is alive.
    Ping,

    /// Twitch will close the connection and asks for a new one.
    Reconnect
}
