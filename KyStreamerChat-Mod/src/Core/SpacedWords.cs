// SpacedWords.cs - turns a name from the code into words a player reads.

using System.Text;

namespace KyStreamerChat.Core;

/// <summary>
///     Turns a name from the code into words a player reads: InPlaceOfGameChat is "In place of game chat".
/// </summary>
internal static class SpacedWords
{
    internal static string Of(string name)
    {
        var words = new StringBuilder();
        for (int i = 0; i < (name ?? "").Length; i++)
        {
            char c = name[i];
            bool digitStarts = i > 0 && char.IsDigit(c) && !char.IsDigit(name[i - 1]);
            bool starts = i > 0 && (char.IsUpper(c) || digitStarts);
            words.Append(starts ? " " : "").Append(i > 0 ? char.ToLowerInvariant(c) : c);
        }

        RuleLog.Verbose($"SpacedWords.Of: {name} is '{words}'");
        return words.ToString();
    }
}
