// JsonValue.cs - one value of a JSON answer; asking for something that is not there gives an empty value.

using System;
using System.Collections.Generic;

namespace KyStreamerChat.Core.Json;

/// <summary>
///     One value of a JSON answer. Asking for something that is not there gives <see cref="None" />, so a service that
///     leaves a field out never breaks the reading: <c>answer["emote_set"]["emotes"].Items</c> is then empty.
/// </summary>
internal sealed class JsonValue
{
    internal static readonly JsonValue None = new();

    /// The members of an object; null for every other value.
    internal Dictionary<string, JsonValue> Members { get; set; }

    /// The entries of a list; empty for every other value.
    internal IReadOnlyList<JsonValue> Items { get; set; } = Array.Empty<JsonValue>();

    /// A text, a number as it was written, "true" or "false"; empty for every other value.
    internal string Text { get; set; } = "";

    internal bool IsTrue => Text == "true";

    internal JsonValue this[string name] =>
        Members != null && Members.TryGetValue(name, out JsonValue value) ? value : None;
}
