// BusyChat.cs - the chat of a big channel, shared by the benchmarks.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;

namespace KyStreamerChat.Tests.Benchmarks;

/// <summary>The chat of a big channel: 3000 emotes, messages of the usual length, some with emotes and emoji.</summary>
internal static class BusyChat
{
    internal const int EmoteCount = 3000;

    internal static ChatEmote[] Emotes()
    {
        return Enumerable.Range(0, EmoteCount).Select(i => new ChatEmote
        {
            Service = EmoteService.SevenTv,
            Id = "id" + i,
            Name = "Emote" + i
        }).ToArray();
    }

    internal static ChatMessage Message(int number)
    {
        return new ChatMessage
        {
            Platform = ChatPlatform.Twitch,
            Id = "m" + number,
            UserId = "u" + number % 40,
            Author = "Viewer" + number % 40,
            Colour = "#0000FF",
            Text = $"that was Emote{number} Emote{number * 7 % EmoteCount} a really good fight \U0001F602 <b>wow</b>",
            At = number
        };
    }

    /// The history of the box; every tenth message is a gift.
    internal static ChatLog Log(int messages)
    {
        var log = new ChatLog();
        log.SetCapacity(messages);
        foreach (ChatMessage message in Enumerable.Range(0, messages).Select(Message))
        {
            message.Support = message.At % 10 < 1 ? SupportKind.Gifted : SupportKind.None;
            log.Add(message);
        }

        return log;
    }

    internal static string SevenTvList()
    {
        IEnumerable<string> all = Emotes().Select(e =>
            $"{{\"id\":\"{e.Id}\",\"name\":\"{e.Name}\",\"flags\":0,\"data\":{{\"animated\":true,\"flags\":0}}}}");
        return $"{{\"id\":\"set\",\"emotes\":[{string.Join(",", all)}]}}";
    }
}
