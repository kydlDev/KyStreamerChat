// YouTubeChat.cs - reads one part of a YouTube live chat.

using System;
using System.Globalization;
using System.Linq;
using System.Text;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.YouTube.Domain;

/// <summary>Reads one part of a YouTube live chat: messages, removals, and when to ask for the next part.</summary>
internal static class YouTubeChat
{
    private const double ShortestWait = 1d;
    private const double LongestWait = 4d;
    private const double Milliseconds = 1000d;

    internal static YouTubeAnswer Read(byte[] part)
    {
        JsonValue chat = JsonReader.Read(part)["continuationContents"]["liveChatContinuation"];
        YouTubeAnswer answer = Next(chat);
        answer.Events.AddRange(chat["actions"].Items.Select(From).Where(e => e.Kind != ChatEventKind.Other));
        RuleLog.Verbose($"YouTubeChat.Read: events={answer.Events.Count}, wait={answer.WaitSeconds:0.0} s");
        return answer;
    }

    /// Where the chat goes on, and how long YouTube wants us to wait.
    internal static YouTubeAnswer Next(JsonValue chat)
    {
        JsonValue next = (chat["continuations"].Items.FirstOrDefault() ?? JsonValue.None).Members?.Values
            .FirstOrDefault(v => v["continuation"].Text.Length > 0) ?? JsonValue.None;
        bool told = double.TryParse(next["timeoutMs"].Text, NumberStyles.Float, CultureInfo.InvariantCulture,
            out double wait);
        var answer = new YouTubeAnswer
        {
            Token = next["continuation"].Text,
            WaitSeconds = Math.Max(ShortestWait, Math.Min(LongestWait, told ? wait / Milliseconds : LongestWait))
        };
        RuleLog.Verbose($"YouTubeChat.Next: goes on={answer.Token.Length > 0}, wait={answer.WaitSeconds:0.0} s");
        return answer;
    }

    private static ChatEvent From(JsonValue action)
    {
        string message = action["removeChatItemAction"]["targetItemId"].Text +
                         action["markChatItemAsDeletedAction"]["targetItemId"].Text;
        string author = action["removeChatItemByAuthorAction"]["externalChannelId"].Text +
                        action["markChatItemsByAuthorAsDeletedAction"]["externalChannelId"].Text;
        JsonValue item = action["addChatItemAction"]["item"];
        JsonValue said = YouTubeSupport.Body(item);
        JsonValue banner = action["addBannerToLiveChatCommand"]["bannerRenderer"]["liveChatBannerRenderer"];
        ChatMessage raid = YouTubeSupport.Raid(banner);
        var result = new ChatEvent();
        if (raid != null)
        {
            result = new ChatEvent { Kind = ChatEventKind.Message, Message = raid };
        }
        else if (said.Members != null)
        {
            result = new ChatEvent { Kind = ChatEventKind.Message, Message = Message(said) };
            YouTubeSupport.Fill(item, result.Message);
        }
        else if (message.Length > 0)
        {
            result = new ChatEvent { Kind = ChatEventKind.MessageDeleted, Subject = message };
        }
        else if (author.Length > 0)
        {
            result = new ChatEvent { Kind = ChatEventKind.UserCleared, Subject = author };
        }
        else
        {
            result.Subject = "nothing for the box";
        }

        if (RuleLog.Due("YouTubeChat.From", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeChat.From", RuleLog.StatusSeconds, $"YouTubeChat.From: returns {result.Kind}");
        }

        return result;
    }

    private static ChatMessage Message(JsonValue said)
    {
        JsonValue author = YouTubeSupport.Author(said);
        string name = author["authorName"]["simpleText"].Text + author["authorName"]["content"].Text;
        var message = new ChatMessage
        {
            Platform = ChatPlatform.YouTube,
            Id = said["id"].Text,
            UserId = said["authorExternalChannelId"].Text,
            Author = name.Trim().TrimStart('@'),
            IsModerator = author["authorBadges"].Items.Any(IsModerator),
            IsSubscriber = author["authorBadges"].Items.Any(IsMember)
        };
        var text = new StringBuilder();
        foreach (JsonValue run in said["message"]["runs"].Items)
        {
            JsonValue picture = run["emoji"]["image"]["thumbnails"].Items.LastOrDefault();
            string word = picture == null ? "" : Word(run["emoji"]);
            text.Append(word.Length == 0 ? run["text"].Text : $" {word} ");
            if (word.Length > 0)
            {
                message.Emotes[word] = picture["url"].Text;
            }
        }

        message.Text = text.ToString().Trim();
        if (RuleLog.Due("YouTubeChat.Message", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeChat.Message", RuleLog.StatusSeconds,
                $"YouTubeChat.Message: {message.Id}, length={message.Text.Length}, emotes={message.Emotes.Count}");
        }

        return message;
    }

    private static bool IsModerator(JsonValue badge)
    {
        string kind = badge["liveChatAuthorBadgeRenderer"]["icon"]["iconType"].Text;
        if (RuleLog.Due("YouTubeChat.IsModerator", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeChat.IsModerator", RuleLog.StatusSeconds, $"YouTubeChat.IsModerator: badge {kind}");
        }

        return kind == "MODERATOR";
    }

    // the badge of a member is a picture of the channel's own; every other badge is one of YouTube's icons
    private static bool IsMember(JsonValue badge)
    {
        JsonValue picture = badge["liveChatAuthorBadgeRenderer"]["customThumbnail"];
        if (RuleLog.Due("YouTubeChat.IsMember", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeChat.IsMember", RuleLog.StatusSeconds,
                $"YouTubeChat.IsMember: own picture={picture.Members != null}");
        }

        return picture.Members != null;
    }

    // the emoji itself, or its name when it is the channel's own or made of parts the text clean-up takes apart
    private static string Word(JsonValue emoji)
    {
        string own = emoji["emojiId"].Text;
        string name = emoji["shortcuts"].Items.FirstOrDefault()?.Text ?? "";
        bool plain = !emoji["isCustomEmoji"].IsTrue && own.Length > 0 &&
                     own.All(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format);
        if (RuleLog.Due("YouTubeChat.Word", RuleLog.StatusSeconds))
        {
            RuleLog.Every("YouTubeChat.Word", RuleLog.StatusSeconds, $"YouTubeChat.Word: {name}, plain={plain}");
        }

        return plain ? own : name;
    }
}
