// EmotePictures.cs - the pictures of the emotes that are in the chat now.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     The pictures of the emotes that are in the chat now. Only an emote somebody uses is downloaded, a few at a time;
///     the ones that were not used for longest leave when there are too many.
/// </summary>
internal sealed class EmotePictures
{
    // Twitch's badge of a moderator, for all platforms (user, 2026-12-25); loaded from Twitch like an emote
    private const string ModeratorBadge =
        "https://static-cdn.jtvnw.net/badges/v1/3267646d-33f0-4b17-b3df-f923a41db1d0/2";

    private const float IconHeight = 0.95f;
    private const int MostKept = 150;
    private const int MostLoading = 4;
    private const string StillMark = " still";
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

    /// The place the picture for a word of this message needs; null when it is no emote or the picture is not there
    /// yet. The platform's own emotes come first, then the three services, then the smileys people type.
    internal EmotePlace Find(string word, ChatMessage message, bool animated)
    {
        ChatEmote emote = null;
        if (!message.Emotes.TryGetValue(word, out string address))
        {
            emote = _book.Find(word);
            address = emote == null ? Typed(word) : Address(emote, animated);
        }

        EmotePicture picture = address.Length == 0 ? null : Get(address, animated, emote != null && emote.OnTop);
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Find", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmotePictures.Find", RuleLog.StatusSeconds,
                $"EmotePictures.Find: {word}, address='{address}', ready={picture?.Ready}");
        }

        return picture != null && picture.Ready ? picture.Place : null;
    }

    /// The place of one of the mod's own icons.
    internal EmotePlace Icon(ChatIcon icon)
    {
        string key = icon.ToString();
        if (!_byAddress.TryGetValue(key, out EmotePicture picture))
        {
            picture = new EmotePicture(new EmotePlace { Number = ++_lastNumber, Height = IconHeight }, icon);
            Keep(key, picture);
        }

        picture.UsedIn = _build;
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Icon", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmotePictures.Icon", RuleLog.StatusSeconds, $"EmotePictures.Icon: {key}, " +
                                                                      $"{picture.Place.Number}");
        }

        return picture.Place;
    }

    /// The place of the moderator's badge; null while it is not there yet.
    internal EmotePlace Moderator()
    {
        EmotePicture picture = Get(ModeratorBadge, false, false);
        picture.Place.Height = IconHeight;
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Moderator", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmotePictures.Moderator", RuleLog.StatusSeconds,
                $"EmotePictures.Moderator: ready={picture.Ready}, failed={picture.Failed}");
        }

        return picture.Ready ? picture.Place : null;
    }

    /// The picture with this number; null when it has left.
    internal EmotePicture Numbered(int number)
    {
        _byNumber.TryGetValue(number, out EmotePicture picture);
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Numbered", RuleLog.DetailSeconds))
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
            else
            {
                // it is there, it failed, or enough others are on their way
            }
        }

        MakeRoom();
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Tick", RuleLog.DetailSeconds))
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

    // a smiley such as :) or an emoji
    private static string Typed(string word)
    {
        string smiley = Emoticons.Address(word);
        string address = smiley.Length > 0 ? smiley : Emoji.Address(word);
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Typed", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmotePictures.Typed", RuleLog.StatusSeconds, $"EmotePictures.Typed: '{word}', '{address}'");
        }

        return address;
    }

    private static string Address(ChatEmote emote, bool animated)
    {
        string address = animated && emote.IsAnimated ? emote.MovingPicture : emote.StillPicture;
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Address", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmotePictures.Address", RuleLog.StatusSeconds, $"EmotePictures.Address: {address}");
        }

        return address;
    }

    private EmotePicture Get(string address, bool animated, bool onTop)
    {
        string key = animated ? address : address + StillMark;
        if (!_byAddress.TryGetValue(key, out EmotePicture picture))
        {
            picture = new EmotePicture(new EmotePlace { Number = ++_lastNumber, OnTop = onTop }, address, animated);
            Keep(key, picture);
        }

        picture.UsedIn = _build;
        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.Get", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmotePictures.Get", RuleLog.StatusSeconds, $"EmotePictures.Get: {key}");
        }

        return picture;
    }

    private void Keep(string key, EmotePicture picture)
    {
        _byAddress.Add(key, picture);
        _byNumber.Add(picture.Place.Number, picture);
        ModLog.Verbose($"EmotePictures.Keep: {key} is {picture.Place.Number}, kept={_byNumber.Count}");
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
                _byAddress.Remove(_byAddress.First(p => p.Value == old).Key);
                old.Destroy();
            }
        }

        if (RuleLog.IsOn() && ModLog.IsDue("EmotePictures.MakeRoom", RuleLog.DetailSeconds))
        {
            ModLog.Every("EmotePictures.MakeRoom", RuleLog.DetailSeconds,
                $"EmotePictures.MakeRoom: too many={tooMany}, kept={_byNumber.Count}");
        }
    }
}
