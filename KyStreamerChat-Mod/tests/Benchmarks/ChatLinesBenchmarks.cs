// ChatLinesBenchmarks.cs - what it costs to build the text of a full chat box after a new message.

using BenchmarkDotNet.Attributes;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Tests.Benchmarks;

/// <summary>What it costs to build the text of a full chat box after a new message, at the biggest size.</summary>
[MemoryDiagnoser]
public class ChatLinesBenchmarks
{
    private readonly ChatLog _log = new();

    [Params(50, 200)] public int Messages { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _log.SetCapacity(Messages);
        for (int i = 0; i < Messages; i++)
        {
            _log.Add(new ChatMessage
            {
                Platform = ChatPlatform.Twitch,
                Author = "Viewer" + i,
                Colour = "#0000FF",
                Text = "a message of the usual length with <b>one</b> tag"
            });
        }
    }

    [Benchmark]
    public string Build()
    {
        return ChatLines.Build(_log.Messages, true, false);
    }
}
