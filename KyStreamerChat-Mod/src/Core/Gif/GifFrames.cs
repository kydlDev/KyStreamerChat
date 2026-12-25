// GifFrames.cs - collects the pictures of a GIF and thins them out when there are too many.

using System;
using System.Collections.Generic;

namespace KyStreamerChat.Core.Gif;

/// <summary>
///     Collects the pictures of a GIF. Some emotes have hundreds; over the limit every second one is left out and its
///     time goes to the one before, so the animation keeps its length and its memory stays small.
/// </summary>
internal sealed class GifFrames
{
    private const int Pair = 2;
    private readonly List<GifFrame> _kept = new();
    private readonly int _most;
    private int _seen;
    private int _step = 1;

    internal GifFrames(int most)
    {
        _most = Math.Max(1, most);
        RuleLog.Verbose($"GifFrames: at most {_most}");
    }

    internal IReadOnlyList<GifFrame> Kept => _kept;

    /// Adds a copy of the picture, or only its time when it is left out. Returns how many are kept.
    internal int Add(byte[] pixels, double seconds)
    {
        bool keep = _seen % _step == 0;
        if (keep && _kept.Count == _most)
        {
            ThinOut();
            keep = _seen % _step == 0;
        }

        if (keep)
        {
            _kept.Add(new GifFrame { Pixels = (byte[])pixels.Clone(), Seconds = seconds });
        }
        else
        {
            _kept[_kept.Count - 1].Seconds += seconds;
        }

        _seen++;
        if (RuleLog.Due("GifFrames.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GifFrames.Add", RuleLog.DetailSeconds, $"GifFrames.Add: seen={_seen}, kept={_kept.Count}");
        }

        return _kept.Count;
    }

    private void ThinOut()
    {
        for (int i = _kept.Count - 1; i > 0; i--)
        {
            if (i % Pair != 0)
            {
                _kept[i - 1].Seconds += _kept[i].Seconds;
                _kept.RemoveAt(i);
            }
        }

        _step *= Pair;
        RuleLog.Verbose($"GifFrames.ThinOut: every {_step}. picture is kept, now {_kept.Count}");
    }
}
