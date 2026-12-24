// ChatMessage.cs - one message of the chat box.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     One message, as the platform sent it: the text is cleaned when it is shown. <c>Id</c> and <c>UserId</c> are the
///     platform's own, so a moderator's delete finds the message again.
/// </summary>
internal sealed class ChatMessage
{
    internal ChatPlatform Platform { get; set; }
    internal string Id { get; set; } = "";
    internal string UserId { get; set; } = "";
    internal string Author { get; set; } = "";

    /// The author's colour as <c>#RRGGBB</c>; empty when the author never chose one.
    internal string Colour { get; set; } = "";

    internal string Text { get; set; } = "";

    /// When it arrived, in seconds of the mod's clock.
    internal double At { get; set; }
}
