// EmoteBook.cs - finds the emote for a word of the chat.

using System.Collections.Generic;
using System.Linq;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Finds the emote for a word of the chat. When several services have the same word, an emote of the channel beats
///     a global one, then 7TV beats BTTV and BTTV beats FFZ.
/// </summary>
internal sealed class EmoteBook
{
    private readonly Dictionary<string, ChatEmote>[] _channel = Shelves();
    private readonly Dictionary<string, ChatEmote>[] _global = Shelves();

    /// Counts every change, so a text is only built again when it has to be.
    internal int Version { get; private set; }

    internal int Count => _channel.Concat(_global).Sum(shelf => shelf.Count);

    /// Replaces a whole list. Returns how many emotes it holds now.
    internal int Set(EmoteService service, bool ofChannel, IEnumerable<ChatEmote> emotes)
    {
        Dictionary<string, ChatEmote> shelf = Shelf(service, ofChannel);
        shelf.Clear();
        foreach (ChatEmote emote in emotes)
        {
            shelf[emote.Name] = emote;
        }

        Version++;
        RuleLog.Verbose($"EmoteBook.Set: {service}, channel={ofChannel}, emotes={shelf.Count}");
        return shelf.Count;
    }

    /// The channel got a new emote, or one got a new name, while the player watches.
    internal int Add(ChatEmote emote)
    {
        Remove(emote.Service, emote.Id);
        Dictionary<string, ChatEmote> shelf = Shelf(emote.Service, true);
        shelf[emote.Name] = emote;
        Version++;
        RuleLog.Verbose($"EmoteBook.Add: {emote.Service} {emote.Name}, now {shelf.Count}");
        return shelf.Count;
    }

    /// The channel removed an emote. Returns whether it was there.
    internal bool Remove(EmoteService service, string id)
    {
        Dictionary<string, ChatEmote> shelf = Shelf(service, true);
        string name = shelf.Values.FirstOrDefault(e => e.Id == id)?.Name;
        bool removed = name != null && shelf.Remove(name);
        Version += removed ? 1 : 0;
        RuleLog.Verbose($"EmoteBook.Remove: {service} {id}, name={name ?? "<none>"}, removed={removed}");
        return removed;
    }

    /// The player left the channel: only the global emotes stay. Returns how many are left.
    internal int ForgetChannel()
    {
        foreach (Dictionary<string, ChatEmote> shelf in _channel)
        {
            shelf.Clear();
        }

        Version++;
        RuleLog.Verbose($"EmoteBook.ForgetChannel: left={Count}");
        return Count;
    }

    /// No emotes at all. Returns how many there were.
    internal int Clear()
    {
        int count = Count;
        foreach (Dictionary<string, ChatEmote> shelf in _global)
        {
            shelf.Clear();
        }

        ForgetChannel();
        RuleLog.Verbose($"EmoteBook.Clear: removed={count}");
        return count;
    }

    /// The emote for this word, or null.
    internal ChatEmote Find(string word)
    {
        ChatEmote found = Find(_channel, word) ?? Find(_global, word);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("EmoteBook.Find", RuleLog.StatusSeconds, $"EmoteBook.Find: {word} is " +
                $"{found?.Id ?? "<none>"}");
        }

        return found;
    }

    private static ChatEmote Find(Dictionary<string, ChatEmote>[] shelves, string word)
    {
        ChatEmote found = null;
        for (int i = shelves.Length - 1; found == null && i >= 0; i--) // the last service is the strongest
        {
            shelves[i].TryGetValue(word, out found);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("EmoteBook.Find.Shelves", RuleLog.StatusSeconds, $"EmoteBook.Find: found={found != null}");
        }

        return found;
    }

    private Dictionary<string, ChatEmote> Shelf(EmoteService service, bool ofChannel)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("EmoteBook.Shelf", RuleLog.DetailSeconds, $"EmoteBook.Shelf: {service}, {ofChannel}");
        }

        return (ofChannel ? _channel : _global)[(int)service];
    }

    private static Dictionary<string, ChatEmote>[] Shelves()
    {
        Dictionary<string, ChatEmote>[] shelves =
        {
            new Dictionary<string, ChatEmote>(), new Dictionary<string, ChatEmote>(),
            new Dictionary<string, ChatEmote>()
        };
        RuleLog.Verbose($"EmoteBook.Shelves: returns {shelves.Length}");
        return shelves;
    }
}
