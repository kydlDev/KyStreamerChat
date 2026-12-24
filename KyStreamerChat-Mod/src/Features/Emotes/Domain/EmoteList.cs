// EmoteList.cs - the emotes of one answer of a service.

using System.Collections.Generic;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>The emotes of one answer of a service.</summary>
internal sealed class EmoteList
{
    /// The number of a 7TV set: changes of a channel's emotes are announced under it.
    internal string SetId { get; set; } = "";

    internal List<ChatEmote> Emotes { get; set; } = new();
}
