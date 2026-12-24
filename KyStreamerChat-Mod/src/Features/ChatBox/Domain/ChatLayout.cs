// ChatLayout.cs - where the stream chat is shown next to Valheim's own chat.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>Where the stream chat is shown next to Valheim's own chat.</summary>
internal enum ChatLayout
{
    /// In the place of the game chat, which comes back while the player types or when a player writes.
    InPlaceOfGameChat,

    /// Directly above the game chat.
    AboveGameChat,

    /// One box for both; ChatView says which of them it shows.
    Tabs
}
