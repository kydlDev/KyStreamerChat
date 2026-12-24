// KickEvents.cs - turns a message of Kick's open line into what the mod does with it.

using System.Linq;
using System.Text.RegularExpressions;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Kick.Domain;

/// <summary>
///     Turns a message of Kick's open line into what the mod does with it. The contents come as a JSON text inside the
///     JSON message.
/// </summary>
internal static class KickEvents
{
    internal const string Pong = "{\"event\":\"pusher:pong\",\"data\":{}}";
    private const string Start = "App\\Events\\";

    // Kick writes its own emotes into the text: [emote:37226:KEKW]
    private static readonly Regex Emote = new(@"\[emote:(\d{1,12}):([^\]\s]{1,60})\]", RegexOptions.CultureInvariant);

    internal static ChatEvent From(JsonValue line)
    {
        string name = line["event"].Text;
        bool known = name.StartsWith(Start, System.StringComparison.Ordinal);
        JsonValue data = known && line["data"].Text.Length > 0 ? JsonReader.Read(line["data"].Text) : line["data"];
        ChatEvent result = (known ? name.Substring(Start.Length) : name) switch
        {
            "ChatMessageEvent" => new ChatEvent { Kind = ChatEventKind.Message, Message = Message(data) },
            "MessageDeletedEvent" => About(ChatEventKind.MessageDeleted, data["message"]["id"].Text),
            "UserBannedEvent" => About(ChatEventKind.UserCleared, data["user"]["id"].Text),
            "ChatroomClearEvent" => About(ChatEventKind.ChatCleared, ""),
            "pusher_internal:subscription_succeeded" => About(ChatEventKind.Joined, line["channel"].Text),
            "pusher:ping" => About(ChatEventKind.Ping, ""),
            "pusher:error" => About(ChatEventKind.Reconnect, line["data"].Text),
            _ => About(ChatEventKind.Other, name)
        };
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KickEvents.From", RuleLog.StatusSeconds, $"KickEvents.From: {name} is {result.Kind}");
        }

        return result;
    }

    private static ChatEvent About(ChatEventKind kind, string subject)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KickEvents.About", RuleLog.StatusSeconds, $"KickEvents.About: {kind}, {subject}");
        }

        return new ChatEvent { Kind = kind, Subject = subject };
    }

    private static ChatMessage Message(JsonValue data)
    {
        string content = data["content"].Text;
        var badges = data["sender"]["identity"]["badges"].Items.Select(b => b["type"].Text).ToList();
        var message = new ChatMessage
        {
            Platform = ChatPlatform.Kick,
            Id = data["id"].Text,
            UserId = data["sender"]["id"].Text,
            Author = data["sender"]["username"].Text,
            Colour = data["sender"]["identity"]["color"].Text,
            Text = Emote.Replace(content, " $2 ").Trim(),
            IsModerator = badges.Contains("moderator"),
            IsSubscriber = badges.Contains("subscriber") || badges.Contains("founder"),
            ReplyTo = data["metadata"]["original_sender"]["username"].Text
        };
        foreach (GroupCollection found in Emote.Matches(content).Cast<Match>().Select(m => m.Groups))
        {
            message.Emotes[found[2].Value] = $"https://files.kick.com/emotes/{found[1].Value}/fullsize";
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("KickEvents.Message", RuleLog.StatusSeconds,
                $"KickEvents.Message: {message.Id}, length={message.Text.Length}, emotes={message.Emotes.Count}");
        }

        return message;
    }
}
