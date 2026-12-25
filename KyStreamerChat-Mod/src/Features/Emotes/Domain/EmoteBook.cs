// EmoteBook.cs - finds the emote for a word of the chat.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Emotes.Domain;

/// <summary>
///     Finds the emote for a word of the chat. When several services have the same word, an emote of a channel beats
///     one for everybody, then 7TV beats BTTV and BTTV beats FFZ. The channels of all platforms share their emotes: it
///     is the same streamer. <see cref="ChatPlatform.Game" /> stands for the emotes of everybody.
/// </summary>
internal sealed class EmoteBook
{
    private readonly Dictionary<(EmoteService, ChatPlatform), Dictionary<string, ChatEmote>> _shelves = new();
    private Dictionary<string, ChatEmote> _found;

    /// Counts every change, so a text is only built again when it has to be.
    internal int Version { get; private set; }

    internal int Count => _shelves.Values.Sum(shelf => shelf.Count);

    /// Replaces a whole list; the same list again changes nothing. Returns how many emotes it holds now.
    internal int Set(EmoteService service, ChatPlatform owner, IEnumerable<ChatEmote> emotes)
    {
        var shelf = new Dictionary<string, ChatEmote>();
        foreach (ChatEmote emote in emotes)
        {
            shelf[emote.Name] = emote;
        }

        bool same = _shelves.TryGetValue((service, owner), out Dictionary<string, ChatEmote> before) &&
                    before.Count == shelf.Count &&
                    shelf.All(e => before.TryGetValue(e.Key, out ChatEmote old) && old.Id == e.Value.Id);
        if (!same)
        {
            _shelves[(service, owner)] = shelf;
            Changed();
        }

        RuleLog.Verbose($"EmoteBook.Set: {service} of {owner}, emotes={shelf.Count}, same as before={same}");
        return shelf.Count;
    }

    /// A channel's emote came, left or got another name while the player watches. Returns how many the list holds now.
    internal int Apply(EmoteChange change, ChatPlatform owner)
    {
        Dictionary<string, ChatEmote> shelf = Shelf(change.Service, owner);
        ChatEmote old = shelf.Values.FirstOrDefault(e => e.Id == change.Id);
        if (old != null)
        {
            shelf.Remove(old.Name);
        }

        ChatEmote now = change.Added ?? Renamed(old, change.NewName);
        if (now != null)
        {
            shelf[now.Name] = now;
        }

        Changed();
        RuleLog.Verbose($"EmoteBook.Apply: {change.Service} of {owner}, {old?.Name ?? "<none>"} -> " +
                        $"{now?.Name ?? "<none>"}");
        return shelf.Count;
    }

    private Dictionary<string, ChatEmote> Shelf(EmoteService service, ChatPlatform owner)
    {
        if (!_shelves.TryGetValue((service, owner), out Dictionary<string, ChatEmote> shelf))
        {
            shelf = new Dictionary<string, ChatEmote>();
            _shelves[(service, owner)] = shelf;
        }

        RuleLog.Verbose($"EmoteBook.Shelf: {service} of {owner}, emotes={shelf.Count}");
        return shelf;
    }

    // null when the emote is not known or has no new name: then it left
    private static ChatEmote Renamed(ChatEmote emote, string name)
    {
        bool stays = emote != null && name.Length > 0;
        if (stays)
        {
            emote.Name = name;
        }

        RuleLog.Verbose($"EmoteBook.Renamed: '{name}', stays={stays}");
        return stays ? emote : null;
    }

    /// The emotes of one platform's channel, or of everybody. Returns how many were taken away.
    internal int Forget(ChatPlatform owner)
    {
        int before = Count;
        foreach ((EmoteService, ChatPlatform) key in _shelves.Keys.Where(k => k.Item2 == owner).ToList())
        {
            _shelves.Remove(key);
        }

        Changed();
        RuleLog.Verbose($"EmoteBook.Forget: {owner}, taken away={before - Count}");
        return before - Count;
    }

    /// No emotes at all. Returns how many there were.
    internal int Clear()
    {
        int count = Count;
        _shelves.Clear();
        Changed();
        RuleLog.Verbose($"EmoteBook.Clear: removed={count}");
        return count;
    }

    /// The emote for this word, or null.
    internal ChatEmote Find(string word)
    {
        _found ??= Merge();
        _found.TryGetValue(word, out ChatEmote emote);
        if (RuleLog.Due("EmoteBook.Find", RuleLog.StatusSeconds))
        {
            RuleLog.Every("EmoteBook.Find", RuleLog.StatusSeconds, $"EmoteBook.Find: {word} is " +
                                                                   $"{emote?.Id ?? "<none>"}");
        }

        return emote;
    }

    // all lists in one, the strongest written last
    private Dictionary<string, ChatEmote> Merge()
    {
        var all = new Dictionary<string, ChatEmote>();
        foreach (KeyValuePair<(EmoteService, ChatPlatform), Dictionary<string, ChatEmote>> shelf in _shelves
                     .OrderBy(s => s.Key.Item2 != ChatPlatform.Game).ThenBy(s => s.Key.Item1))
        {
            foreach (KeyValuePair<string, ChatEmote> emote in shelf.Value)
            {
                all[emote.Key] = emote.Value;
            }
        }

        RuleLog.Verbose($"EmoteBook.Merge: returns {all.Count} words from {_shelves.Count} lists");
        return all;
    }

    private void Changed()
    {
        _found = null;
        Version++;
        RuleLog.Verbose($"EmoteBook.Changed: version={Version}");
    }
}
