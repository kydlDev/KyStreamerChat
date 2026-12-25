// ChatLinesBenchmarks.cs - what it costs to write the chat box again after a new message.

using BenchmarkDotNet.Attributes;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;

namespace KyStreamerChat.Tests.Benchmarks;

/// <summary>
///     What it costs to write the chat box again after a new message, with a history of 200 messages and 3000 emotes.
///     It runs at most four times a second; the budget is the one of a frame, because it all happens in one.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class ChatLinesBenchmarks
{
    private const int History = 200;
    private readonly EmoteBook _book = new();
    private readonly EmoteChange _change = new() { Service = EmoteService.SevenTv, Id = "id1", NewName = "Emote1" };
    private readonly ChatLog _log = BusyChat.Log(History);
    private readonly EmotePlace _place = new() { Number = 7, Height = 1.4f };
    private readonly WritableText _writable = new(_ => true);

    [Params(10, 50)] public int Rows { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _book.Set(EmoteService.SevenTv, ChatPlatform.Twitch, BusyChat.Emotes());
    }

    [Benchmark]
    public string ANewMessage()
    {
        return ChatLines.Build(NewestMessages.Take(_log.Messages, true, Rows), true, _ => EmoteText.Icon(_place), Said);
    }

    [Benchmark]
    public string ANewEmote()
    {
        _book.Apply(_change, ChatPlatform.Twitch);
        return ANewMessage();
    }

    private string Said(ChatMessage message)
    {
        return _writable.Keep(EmoteText.Write(TextCleaner.Tidy(message.Text), 1.4f, Find));
    }

    private EmotePlace Find(string word)
    {
        return _book.Find(word) == null ? null : _place;
    }
}
