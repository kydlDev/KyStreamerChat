// IrcMessage.cs - one line of the Twitch chat connection, taken apart.

using System.Collections.Generic;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>One line of the Twitch chat connection (IRC), taken apart.</summary>
internal sealed class IrcMessage
{
    /// The extra facts Twitch sends with a line: message id, colour, display name, room id ...
    internal Dictionary<string, string> Tags { get; } = new();

    /// The login name of the sender; empty for a line of the server.
    internal string Sender { get; set; } = "";

    internal string Command { get; set; } = "";

    /// The text after the last " :".
    internal string Text { get; set; } = "";

    /// A tag's value, or an empty text when the line does not carry it.
    internal string Tag(string name)
    {
        string found = Tags.TryGetValue(name, out string value) ? value : "";
        if (RuleLog.Due("IrcMessage.Tag", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IrcMessage.Tag", RuleLog.DetailSeconds,
                $"IrcMessage.Tag: {name}={found}");
        }

        return found;
    }
}
