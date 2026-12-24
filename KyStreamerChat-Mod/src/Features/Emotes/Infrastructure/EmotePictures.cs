// EmotePictures.cs - the pictures of the emotes that are in the chat now.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyStreamerChat.Features.Emotes.Domain;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     The pictures of the emotes that are in the chat now. Only an emote somebody uses is downloaded, a few at a time;
///     the ones that were not used for longest leave when there are too many.
/// </summary>
internal sealed class EmotePictures
{
    private const int MostKept = 150;
    private const int MostLoading = 4;
    private readonly EmoteBook _book;
    private readonly Dictionary<string, EmotePicture> _byAddress = new();
    private readonly Dictionary<int, EmotePicture> _byNumber = new();
    private int _build;
    private int _lastNumber;

    internal EmotePictures(EmoteBook book)
    {
        _book = book;
        ModLog.Verbose($"EmotePictures: emotes={book.Count}");
    }

    /// Counts every change that makes the text look different.
    internal int Version { get; private set; }

    internal int ReadyCount => _byNumber.Values.Count(p => p.Ready);

    /// A new text is written: everything it asks for with Find counts as used.
    internal int BeginText()
    {
        _build++;
        ModLog.Verbose($"EmotePictures.BeginText: build={_build}, kept={_byNumber.Count}");
        return _build;
    }

    /// The place an emote needs; null when the word is no emote or its picture is not there yet.
    internal EmotePlace Find(string word, bool animated)
    {
        ChatEmote emote = _book.Find(word);
        EmotePicture picture = emote == null ? null : Get(emote, animated);
        if (RuleLog.IsOn())
        {
            ModLog.Every("EmotePictures.Find", RuleLog.StatusSeconds,
                $"EmotePictures.Find: {word}, emote={emote != null}, ready={picture?.Ready}");
        }

        return picture != null && picture.Ready ? picture.Place : null;
    }

    /// The picture with this number; null when it has left.
    internal EmotePicture Numbered(int number)
    {
        _byNumber.TryGetValue(number, out EmotePicture picture);
        if (RuleLog.IsOn())
        {
            ModLog.Every("EmotePictures.Numbered", RuleLog.DetailSeconds,
                $"EmotePictures.Numbered: {number} is {picture?.Address ?? "<gone>"}");
        }

        return picture;
    }

    /// Every frame: goes on with the downloads. Returns how many are running.
    internal int Tick()
    {
        int loading = 0;
        foreach (EmotePicture picture in _byNumber.Values)
        {
            if (picture.Loading)
            {
                loading++;
                Version += picture.Tick() ? 1 : 0;
            }
            else if (!picture.Ready && !picture.Failed && loading < MostLoading)
            {
                loading += picture.Begin() ? 1 : 0;
            }
        }

        MakeRoom();
        if (RuleLog.IsOn())
        {
            ModLog.Every("EmotePictures.Tick", RuleLog.DetailSeconds,
                $"EmotePictures.Tick: loading={loading}, kept={_byNumber.Count}, version={Version}");
        }

        return loading;
    }

    /// Forgets every picture. Returns how many there were.
    internal int Clear()
    {
        int count = _byNumber.Count;
        foreach (EmotePicture picture in _byNumber.Values)
        {
            picture.Destroy();
        }

        _byNumber.Clear();
        _byAddress.Clear();
        Version++;
        ModLog.Verbose($"EmotePictures.Clear: removed={count}");
        return count;
    }

    private EmotePicture Get(ChatEmote emote, bool animated)
    {
        string address = animated && emote.IsAnimated ? emote.AnimatedUrl : emote.StillUrl;
        if (!_byAddress.TryGetValue(address, out EmotePicture picture))
        {
            picture = new EmotePicture(++_lastNumber, address, emote.OnTop);
            _byAddress.Add(address, picture);
            _byNumber.Add(_lastNumber, picture);
        }

        picture.UsedIn = _build;
        if (RuleLog.IsOn())
        {
            ModLog.Every("EmotePictures.Get", RuleLog.StatusSeconds, $"EmotePictures.Get: {address}");
        }

        return picture;
    }

    // pictures of the text on the screen never leave
    private void MakeRoom()
    {
        int tooMany = _byNumber.Count - MostKept;
        if (tooMany > 0)
        {
            foreach (EmotePicture old in _byNumber.Values.Where(p => p.UsedIn < _build).OrderBy(p => p.UsedIn)
                         .Take(tooMany).ToList())
            {
                _byNumber.Remove(old.Place.Number);
                _byAddress.Remove(old.Address);
                old.Destroy();
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("EmotePictures.MakeRoom", RuleLog.DetailSeconds,
                $"EmotePictures.MakeRoom: too many={tooMany}, kept={_byNumber.Count}");
        }
    }
}
