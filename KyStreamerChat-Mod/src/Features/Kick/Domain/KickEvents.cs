// KickEvents.cs - turns a message of Kick's open line into what the mod does with it.

using System;
using System.Collections.Generic;
using System.Globalization;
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
    private static readonly Regex Emote = new(@"\[emote:(?<id>\d{1,12}):(?<word>[^\]\s]{1,60})\" +
                                              @"]", RegexOptions.CultureInvariant);

    // by name: what is made of the line and the contents in it
    private static readonly Dictionary<string, Func<JsonValue, JsonValue, ChatEvent>> Readers = new()
    {
        { "ChatMessageEvent", (_, data) => new ChatEvent { Kind = ChatEventKind.Message, Message = Message(data) } },
        {
            "SubscriptionEvent",
            (_, data) => Support(SupportKind.Subscribed, data["username"], data["months"], JsonValue.None)
        },
        {
            "GiftedSubscriptionsEvent",
            (_, data) => Support(SupportKind.Gifted, data["gifter_username"], data["gifted_total"],
                data["correlation_id"])
        },
        { "KicksGifted", (_, data) => Kicks(data) },
        {
            "StreamHostEvent",
            (_, data) => Support(SupportKind.Raid, data["host_username"], data["number_viewers"], JsonValue.None)
        },
        { "MessageDeletedEvent", (_, data) => About(ChatEventKind.MessageDeleted, data["message"]["id"].Text) },
        { "UserBannedEvent", (_, data) => About(ChatEventKind.UserCleared, data["user"]["id"].Text) },
        { "ChatroomClearEvent", (_, _) => About(ChatEventKind.ChatCleared, "") },
        {
            "pusher_internal:subscription_succeeded",
            (line, _) => About(ChatEventKind.Joined, line["channel"].Text)
        },
        { "pusher:ping", (_, _) => About(ChatEventKind.Ping, "") },
        { "pusher:error", (line, _) => About(ChatEventKind.Reconnect, line["data"].Text) }
    };

    internal static ChatEvent From(JsonValue line)
    {
        string name = line["event"].Text;
        bool known = name.StartsWith(Start, StringComparison.Ordinal);
        bool ofService = name.StartsWith("pusher", StringComparison.Ordinal);
        bool packed = !ofService && line["data"].Text.Length > 0;
        JsonValue data = packed ? JsonReader.Read(line["data"].Text) : line["data"];
        string kind = known ? name.Substring(Start.Length) : name;
        ChatEvent result = Readers.TryGetValue(kind, out Func<JsonValue, JsonValue, ChatEvent> reader)
            ? reader(line, data)
            : About(ChatEventKind.Other, name);
        if (RuleLog.Due("KickEvents.From", RuleLog.StatusSeconds))
        {
            RuleLog.Every("KickEvents.From", RuleLog.StatusSeconds, $"KickEvents.From: {name} is {result.Kind}");
        }

        return result;
    }

    private static ChatEvent About(ChatEventKind kind, string subject)
    {
        if (RuleLog.Due("KickEvents.About", RuleLog.StatusSeconds))
        {
            RuleLog.Every("KickEvents.About", RuleLog.StatusSeconds, $"KickEvents.About: {kind}, {subject}");
        }

        return new ChatEvent { Kind = kind, Subject = subject };
    }

    // the names of the viewers who got a gift are in the message too: only how many they are is shown
    private static ChatEvent Support(SupportKind kind, JsonValue author, JsonValue count, JsonValue id)
    {
        var message = new ChatMessage
        {
            Platform = ChatPlatform.Kick,
            Id = id.Text,
            Author = author.Text,
            Support = kind,
            SupportCount = Number(count),
            IsSubscriber = kind == SupportKind.Subscribed
        };
        RuleLog.Verbose($"KickEvents.Support: {kind} {message.SupportCount}, id={message.Id}");
        return new ChatEvent { Kind = ChatEventKind.Message, Message = message };
    }

    private static ChatEvent Kicks(JsonValue data)
    {
        ChatEvent result = Support(SupportKind.Kicks, data["sender"]["username"], data["gift"]["amount"],
            data["gift_transaction_id"]);
        result.Message.UserId = data["sender"]["id"].Text;
        result.Message.Colour = data["sender"]["username_color"].Text;
        result.Message.Text = data["message"].Text;
        RuleLog.Verbose($"KickEvents.Kicks: with words={result.Message.Text.Length > 0}");
        return result;
    }

    private static int Number(JsonValue value)
    {
        bool isNumber = int.TryParse(value.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number);
        RuleLog.Verbose($"KickEvents.Number: {number}, is one={isNumber}");
        return number;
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
            Text = Emote.Replace(content, " ${word} ").Trim(),
            IsModerator = badges.Contains("moderator"),
            IsSubscriber = badges.Contains("subscriber") || badges.Contains("founder"),
            IsBot = badges.Contains("bot"),
            ReplyTo = data["metadata"]["original_sender"]["username"].Text
        };
        if (data["type"].Text == "celebration") // what a viewer writes when the subscription is renewed
        {
            message.Support = SupportKind.Subscribed;
            message.SupportCount = Number(data["metadata"]["celebration"]["total_months"]);
        }

        foreach (GroupCollection found in Emote.Matches(content).Cast<Match>().Select(m => m.Groups))
        {
            message.Emotes[found["word"].Value] = $"https://files.kick.com/emotes/{found["id"].Value}/fullsize";
        }

        if (RuleLog.Due("KickEvents.Message", RuleLog.StatusSeconds))
        {
            RuleLog.Every("KickEvents.Message", RuleLog.StatusSeconds,
                $"KickEvents.Message: {message.Id}, length={message.Text.Length}, emotes={message.Emotes.Count}");
        }

        return message;
    }
}
