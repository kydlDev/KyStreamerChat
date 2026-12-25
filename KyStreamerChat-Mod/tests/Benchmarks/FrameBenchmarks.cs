// FrameBenchmarks.cs - what the rules cost in every frame, at the biggest sizes.

using System.Linq;
using BenchmarkDotNet.Attributes;
using KyStreamerChat.Core.Gif;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Twitch.Domain;
using KyStreamerChat.Tests.Common;

namespace KyStreamerChat.Tests.Benchmarks;

/// <summary>What the rules cost in every frame, at the biggest sizes.</summary>
// Runs: every frame
[MemoryDiagnoser]
public class FrameBenchmarks
{
    private const int History = 200;
    private const int Burst = 100;
    private readonly ChatLog _log = BusyChat.Log(History);
    private readonly GifSheet _sheet = GifSheet.Of(GifReader.Read(GifPacker.Moving(32, 100), 100));

    private readonly string[] _lines = Enumerable.Range(0, Burst).Select(i =>
        "@badge-info=subscriber/12;badges=subscriber/12;color=#1E90FF;display-name=Viewer" + i +
        ";emotes=25:0-4;id=abc" + i + ";mod=0;room-id=1;subscriber=1;tmi-sent-ts=1;user-id=" + i +
        " :viewer!viewer@viewer.tmi.twitch.tv PRIVMSG #channel :Kappa this was a really good fight " +
            "@streamer").ToArray();

    private double _now;

    /// 20 gifts and 200 messages, half of them out of sight.
    [Benchmark]
    public int ThePinnedGifts()
    {
        return PinRules.Choose(_log, false, History / 2, History, 600d).Count;
    }

    /// 200 moving emotes in the box.
    [Benchmark]
    public int TheMovingEmotes()
    {
        int sum = 0;
        _now += 0.016d;
        for (int i = 0; i < 200; i++)
        {
            int picture = _sheet.PictureAt(_now + i);
            sum += _sheet.LeftOf(picture) + _sheet.BottomOf(picture);
        }

        return sum;
    }

    /// 100 messages in one frame, more than any chat sends: what waits after a hitch of the game.
    [Benchmark]
    public int ABurstOfMessages()
    {
        var log = new ChatLog();
        foreach (string line in _lines)
        {
            ChatMessage message = TwitchEvents.From(IrcParser.Parse(line)).Message;
            message.IsForStreamer = Mentions.IsForStreamer(message, "streamer");
            if (!HiddenNames.Hides(message, true, "one, two, three"))
            {
                log.Add(message);
            }
        }

        return log.Messages.Count;
    }
}
