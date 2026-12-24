// EmoteChange.cs - a channel got, lost or renamed an emote while the player watches.

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>A channel got, lost or renamed an emote while the player watches.</summary>
internal sealed class EmoteChange
{
    /// The 7TV set or the BTTV channel it belongs to.
    internal string Source { get; set; } = "";

    internal EmoteService Service { get; set; }
    internal string Id { get; set; } = "";

    /// The new emote; null when it was removed or only got another name.
    internal ChatEmote Added { get; set; }

    /// The new name of an emote that is known already; empty otherwise.
    internal string NewName { get; set; } = "";
}
