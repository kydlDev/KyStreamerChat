// TwitchEvent.cs - one thing that happened in the Twitch chat.

using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>One thing that happened in the Twitch chat.</summary>
internal sealed class TwitchEvent
{
    internal TwitchEventKind Kind { get; set; }

    /// The message (Kind Message), else null.
    internal ChatMessage Message { get; set; }

    /// What the event is about: the deleted message, the cleared user, the channel's id or the ping's text.
    internal string Subject { get; set; } = "";
}
