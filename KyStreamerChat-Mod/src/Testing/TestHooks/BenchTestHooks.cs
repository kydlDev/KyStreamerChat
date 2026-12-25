// BenchTestHooks.cs - measures what the mod costs per frame: hooks for the benchmark of the lab suite.

using System;
using System.Globalization;
using KydlCore.Common;
using KyStreamerChat.Features.Twitch.Infrastructure;
using KyStreamerChat.Integrations.Unity;
using UnityEngine;

namespace KyStreamerChat.Testing.TestHooks;

/// <summary>
///     Measures what the mod costs per frame: records the time of every frame without the frame cap of the game, and
///     writes an even stream of made-up chat messages, so two measurements can be compared.
/// </summary>
internal static class BenchTestHooks
{
    private const int MostFrames = 200000;
    private const double Thousand = 1000d;
    private const double Low = 0.99d;
    private const int Viewers = 40, EverySecond = 2;

    // words and emotes everybody has (7TV): some of them move
    private static readonly string[] Texts =
    {
        "hello from the stream", "EZ Clap", "that jump was close PepePls", "what is this place called?",
        "peepoHappy peepoHappy", "FeelsDankMan a longer message that needs a second line in the box, like many do",
        "gg", "PartyParrot PartyParrot PartyParrot", "is this the new version of the game", "FeelsStrongMan Clap"
    };

    private static readonly float[] Frames = new float[MostFrames];
    private static int _count;
    private static int _collections;
    private static double _nextAt;
    private static int _number;
    private static FrameRunner _recorder;
    private static (int Sync, int Target) _usual;
    private static FrameRunner _writer;

    /// Starts to record. The frame cap is off until bench.stop.
    [TestHook("KyStreamerChat.bench.start")]
    private static bool Start()
    {
        _usual = (QualitySettings.vSyncCount, Application.targetFrameRate);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        _count = 0;
        _collections = GC.CollectionCount(0);
        _recorder = FrameRunner.Create("KyStreamerChat bench", Record);
        return _recorder != null;
    }

    /// Ends it and writes the result into the log: frames per second, the usual and the slowest frames.
    [TestHook("KyStreamerChat.bench.stop")]
    private static string Stop(string label)
    {
        _recorder.Stop();
        QualitySettings.vSyncCount = _usual.Sync;
        Application.targetFrameRate = _usual.Target;
        double seconds = 0d;
        for (int i = 0; i < _count; i++)
        {
            seconds += Frames[i];
        }

        Array.Sort(Frames, 0, _count);
        string result = $"{label}: fps={Text(_count / seconds)}, average={Text(seconds * Thousand / _count)} ms, " +
                        $"median={Text(Frames[_count / 2] * Thousand)} ms, " +
                        $"low={Text(Frames[(int)(_count * Low)] * Thousand)} ms, " +
                        $"worst={Text(Frames[_count - 1] * Thousand)} ms, frames={_count}, " +
                        $"collections={GC.CollectionCount(0) - _collections}";
        ModLog.Info("Bench " + result);
        return result;
    }

    /// Writes this many messages a second from now on; 0 ends it.
    [TestHook("KyStreamerChat.bench.chat")]
    private static int Chat(int perSecond)
    {
        _writer?.Stop();
        _nextAt = Time.realtimeSinceStartupAsDouble;
        _writer = perSecond > 0 ? FrameRunner.Create("KyStreamerChat bench chat", () => Write(perSecond)) : null;
        return perSecond;
    }

    private static string Text(double value)
    {
        return value.ToString("0.000", CultureInfo.InvariantCulture);
    }

    private static void Record()
    {
        if (_count < MostFrames)
        {
            Frames[_count++] = Time.unscaledDeltaTime;
        }
    }

    private static void Write(int perSecond)
    {
        if (Time.realtimeSinceStartupAsDouble >= _nextAt)
        {
            _nextAt += 1d / perSecond;
            _number++;
            TwitchFeature.Instance.Handle(
                $"@display-name=Viewer{_number % Viewers};id=bench{_number};user-id={_number % Viewers};subscriber=" +
                $"{_number % EverySecond} :v!v@v PRIVMSG #lab :{Texts[_number % Texts.Length]}");
        }
    }
}
