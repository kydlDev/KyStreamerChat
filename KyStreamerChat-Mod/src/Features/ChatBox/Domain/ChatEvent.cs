// ChatEvent.cs - one thing that happened in the chat of a platform.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>One thing that happened in the chat of a platform.</summary>
internal sealed class ChatEvent
{
    internal ChatEventKind Kind { get; set; }

    /// The message (Kind Message), else null.
    internal ChatMessage Message { get; set; }

    /// What the event is about: the deleted message, the cleared user, the channel's id or the ping's text.
    internal string Subject { get; set; } = "";
}
