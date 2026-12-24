// EmotePlace.cs - what the text has to know about an emote to leave room for it.

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>What the text has to know about an emote to leave room for it.</summary>
internal sealed class EmotePlace
{
    /// The number of the picture; the text carries it, so the picture is found again when it is drawn.
    internal int Number { get; set; }

    /// Width divided by height.
    internal float Shape { get; set; } = 1f;

    /// The height in text sizes; 0 = the size the player chose for emotes.
    internal float Height { get; set; }

    /// Drawn on top of the emote before it.
    internal bool OnTop { get; set; }
}
