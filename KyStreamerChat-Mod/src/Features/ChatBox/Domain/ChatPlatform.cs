// ChatPlatform.cs - where a chat message comes from.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>Where a chat message comes from.</summary>
internal enum ChatPlatform
{
    /// A line of Valheim's own chat, already formatted by the game.
    Game,
    Twitch,
    YouTube,
    Kick
}
