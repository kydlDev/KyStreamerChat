// WebQuestion.cs - what is asked at a web address.

using KyStreamerChat.Bootstrap;

namespace KyStreamerChat.Integrations.Network;

/// <summary>What is asked at a web address.</summary>
internal sealed class WebQuestion
{
    /// How the mod names itself; a question may add what a page needs to know.
    internal static readonly string OwnName = $"KyStreamerChat/{Plugin.ModVersion}";

    internal WebQuestion(string address)
    {
        Address = address;
        RuleLog.Verbose($"WebQuestion: {address}");
    }

    internal string Address { get; }

    /// A JSON text to send; null = only ask.
    internal string Body { get; set; }

    internal string Cookie { get; set; }
    internal string Agent { get; set; } = OwnName + " (Valheim mod)";
}
