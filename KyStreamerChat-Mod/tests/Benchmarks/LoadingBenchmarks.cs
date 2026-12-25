// LoadingBenchmarks.cs - what it costs to read the big answers of the services and the moving emotes.

using System.Linq;
using System.Text;
using BenchmarkDotNet.Attributes;
using KyStreamerChat.Core.Gif;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Features.YouTube.Domain;
using KyStreamerChat.Tests.Common;

namespace KyStreamerChat.Tests.Benchmarks;

/// <summary>
///     What it costs to read the big answers of the services and the moving emotes. All of it runs on background tasks,
///     so no frame waits for it; the budget is the one of the game start.
/// </summary>
// Runs: game start
[MemoryDiagnoser]
public class LoadingBenchmarks
{
    private readonly byte[] _chat = Encoding.UTF8.GetBytes(YouTubeChatText(200));
    private readonly byte[] _emotes = Encoding.UTF8.GetBytes(BusyChat.SevenTvList());
    private readonly byte[] _gif = GifPacker.Moving(112, 60);

    private readonly byte[] _page = Encoding.UTF8.GetBytes(new string('x', 2_000_000) +
                                                           "\"channelId\":\"UCabcdefghijklmnopqrstuv\"");

    /// 60 pictures of 112 x 112, a big one.
    [Benchmark]
    public int AMovingEmote()
    {
        return GifSheet.Of(GifReader.Read(_gif, 100)).Count;
    }

    /// 3000 emotes.
    [Benchmark]
    public int AnEmoteList()
    {
        return EmoteLists.SevenTv(JsonReader.Read(_emotes)).Count;
    }

    /// 200 messages in one answer of YouTube.
    [Benchmark]
    public int AYouTubeAnswer()
    {
        return YouTubeChat.Read(_chat).Events.Count;
    }

    /// Two megabytes.
    [Benchmark]
    public int AYouTubePage()
    {
        return YouTubePages.Live(_page).ChannelId.Length;
    }

    private static string YouTubeChatText(int messages)
    {
        string actions = string.Join(",", Enumerable.Range(0, messages).Select(i =>
            "{\"addChatItemAction\":{\"item\":{\"liveChatTextMessageRenderer\":{\"id\":\"m" + i +
            "\",\"authorExternalChannelId\":\"UCa\",\"authorName\":{\"simpleText\":\"@Ann\"}," +
            "\"message\":{\"runs\":[{\"text\":\"what a good fight this was \"}]}}}}}"));
        return "{\"continuationContents\":{\"liveChatContinuation\":{\"continuations\":[" +
               "{\"timedContinuationData\":{\"timeoutMs\":2500,\"continuation\":\"T2\"}}],\"actions\":" +
                   "[" + actions + "]}}}";
    }
}
