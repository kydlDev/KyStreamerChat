// YouTubeAnswer.cs - what one answer of YouTube told; a part it did not tell is empty.

using System.Collections.Generic;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.YouTube.Domain;

/// <summary>What one answer of YouTube told; a part it did not tell is empty.</summary>
internal sealed class YouTubeAnswer
{
    /// The live stream.
    internal string Video { get; set; } = "";

    /// The channel's id.
    internal string ChannelId { get; set; } = "";

    /// The channel's name with the @, the one viewers tag.
    internal string Handle { get; set; } = "";

    /// Asks for the next part of the chat; empty = the chat is over.
    internal string Token { get; set; } = "";

    /// The version of the page, YouTube wants it back with every question.
    internal string Version { get; set; } = "";

    /// How long to wait before the next question.
    internal double WaitSeconds { get; set; }

    internal List<ChatEvent> Events { get; } = new();
}
