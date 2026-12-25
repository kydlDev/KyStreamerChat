// ChatEmote.cs - one emote: the word a viewer types and where its picture is.

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>One emote: the word a viewer types and where its picture is.</summary>
internal sealed class ChatEmote
{
    internal EmoteService Service { get; set; }
    internal string Id { get; set; } = "";

    /// The word in the chat, exactly as written: capital letters count.
    internal string Name { get; set; } = "";

    /// The address of the still picture (PNG).
    internal string StillPicture { get; set; } = "";

    /// The address of the animation (GIF); empty for an emote that does not move.
    internal string MovingPicture { get; set; } = "";

    /// Drawn on top of the emote before it (7TV calls it zero-width).
    internal bool OnTop { get; set; }

    internal bool IsAnimated => MovingPicture.Length > 0;
}
