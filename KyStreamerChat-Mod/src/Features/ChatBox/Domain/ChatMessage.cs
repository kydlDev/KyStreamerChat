// ChatMessage.cs - one message of the chat box.

using System.Collections.Generic;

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

    /// The author is a moderator of the channel.
    internal bool IsModerator { get; set; }

    /// The author pays for the channel: a subscriber on Twitch and Kick, a member on YouTube.
    internal bool IsSubscriber { get; set; }

    /// The platform marks the author as a chat bot.
    internal bool IsBot { get; set; }

    /// Whom the message answers, when the platform tells it; empty for a message of its own.
    internal string ReplyTo { get; set; } = "";

    /// The message is meant for the streamer: it tags the channel or answers it.
    internal bool IsForStreamer { get; set; }

    /// What the viewer did for the streamer with this message.
    internal SupportKind Support { get; set; }

    /// Months, gifts, bits or Kicks: see Support.
    internal int SupportCount { get; set; }

    /// Money and YouTube's gifts, as the platform writes them.
    internal string SupportAmount { get; set; } = "";

    /// The platform's own emotes in this message: the word in the text and the address of its picture.
    internal Dictionary<string, string> Emotes { get; } = new();

    /// When it arrived, in seconds of the mod's clock.
    internal double At { get; set; }
}
