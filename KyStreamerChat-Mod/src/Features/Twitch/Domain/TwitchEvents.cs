// TwitchEvents.cs - turns a line of the Twitch chat connection into what the mod does with it.

using System;
using System.Linq;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>Turns a line of the Twitch chat connection into what the mod does with it.</summary>
internal static class TwitchEvents
{
    // "/me waves" arrives as \u0001ACTION waves\u0001
    private const string ActionStart = "\u0001ACTION ";
    private const char ActionEnd = '\u0001';

    // one of the first subscribers of a channel wears this badge in place of the subscriber's
    private const string FounderBadge = "founder/";
    private const string BotBadge = "bot-badge/";

    internal static ChatEvent From(IrcMessage irc)
    {
        ChatEvent result;
        switch (irc.Command)
        {
            case "PRIVMSG":
            case "USERNOTICE": // a subscription or a gift, with or without words
                result = Said(irc);
                break;
            case "CLEARMSG":
                result = About(ChatEventKind.MessageDeleted, irc.Tag("target-msg-id"));
                break;
            case "CLEARCHAT":
                result = Cleared(irc.Tag("target-user-id"));
                break;
            case "ROOMSTATE":
                result = About(ChatEventKind.Joined, irc.Tag("room-id"));
                break;
            case "PING":
                result = About(ChatEventKind.Ping, irc.Text);
                break;
            case "RECONNECT":
                result = About(ChatEventKind.Reconnect, "");
                break;
            default:
                result = About(ChatEventKind.Other, irc.Command);
                break;
        }

        if (RuleLog.Due("TwitchEvents.From", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEvents.From", RuleLog.StatusSeconds,
                $"TwitchEvents.From: command={irc.Command}, returns {result.Kind}");
        }

        return result;
    }

    private static ChatEvent Said(IrcMessage irc)
    {
        ChatMessage message = Message(irc);
        SupportKind support = TwitchSupport.Fill(irc, message);
        bool shown = irc.Command == "PRIVMSG" || support != SupportKind.None || message.Text.Length > 0;
        if (RuleLog.Due("TwitchEvents.Said", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEvents.Said", RuleLog.StatusSeconds, $"TwitchEvents.Said: {support}, shown={shown}");
        }

        return shown
            ? new ChatEvent { Kind = ChatEventKind.Message, Message = message }
            : About(ChatEventKind.Other, irc.Tag("msg-id"));
    }

    private static ChatEvent Cleared(string userId)
    {
        ChatEventKind kind = userId.Length > 0 ? ChatEventKind.UserCleared : ChatEventKind.ChatCleared;
        RuleLog.Verbose($"TwitchEvents.Cleared: returns {kind}");
        return About(kind, userId);
    }

    private static ChatEvent About(ChatEventKind kind, string subject)
    {
        if (RuleLog.Due("TwitchEvents.About", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEvents.About", RuleLog.StatusSeconds,
                $"TwitchEvents.About: kind={kind}, subject={subject}");
        }

        return new ChatEvent { Kind = kind, Subject = subject };
    }

    private static ChatMessage Message(IrcMessage irc)
    {
        string[] names = { irc.Tag("display-name"), irc.Tag("login"), irc.Sender };
        var message = new ChatMessage
        {
            Platform = ChatPlatform.Twitch,
            Id = irc.Tag("id"),
            UserId = irc.Tag("user-id"),
            Author = names.FirstOrDefault(n => n.Length > 0) ?? "",
            Colour = irc.Tag("color"),
            Text = Plain(irc.Text),
            IsModerator = irc.Tag("mod") == "1",
            IsSubscriber = irc.Tag("subscriber") == "1" || irc.Tag("badges").Contains(FounderBadge),
            IsBot = irc.Tag("badges").Contains(BotBadge),
            ReplyTo = irc.Tag("reply-parent-user-login")
        };
        TwitchEmotes.Find(irc.Tag("emotes"), message.Text, message.Emotes);
        if (RuleLog.Due("TwitchEvents.Message", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEvents.Message", RuleLog.StatusSeconds,
                $"TwitchEvents.Message: id={message.Id}, length={message.Text.Length}");
        }

        return message;
    }

    private static string Plain(string text)
    {
        string plain = text.StartsWith(ActionStart, StringComparison.Ordinal)
            ? text.Substring(ActionStart.Length).TrimEnd(ActionEnd)
            : text;
        if (RuleLog.Due("TwitchEvents.Plain", RuleLog.StatusSeconds))
        {
            RuleLog.Every("TwitchEvents.Plain", RuleLog.StatusSeconds,
                $"TwitchEvents.Plain: {text.Length} -> {plain.Length} characters");
        }

        return plain;
    }
}
