// TwitchEvents.cs - turns a line of the Twitch chat connection into what the mod does with it.

using System;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.Twitch.Domain;

/// <summary>Turns a line of the Twitch chat connection into what the mod does with it.</summary>
internal static class TwitchEvents
{
    // "/me waves" arrives as \u0001ACTION waves\u0001
    private const string ActionStart = "\u0001ACTION ";
    private const char ActionEnd = '\u0001';

    internal static TwitchEvent From(IrcMessage irc)
    {
        TwitchEvent result;
        switch (irc.Command)
        {
            case "PRIVMSG":
                result = new TwitchEvent { Kind = TwitchEventKind.Message, Message = Message(irc) };
                break;
            case "CLEARMSG":
                result = About(TwitchEventKind.MessageDeleted, irc.Tag("target-msg-id"));
                break;
            case "CLEARCHAT":
                result = Cleared(irc.Tag("target-user-id"));
                break;
            case "ROOMSTATE":
                result = About(TwitchEventKind.Joined, irc.Tag("room-id"));
                break;
            case "PING":
                result = About(TwitchEventKind.Ping, irc.Text);
                break;
            case "RECONNECT":
                result = About(TwitchEventKind.Reconnect, "");
                break;
            default:
                result = About(TwitchEventKind.Other, irc.Command);
                break;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("TwitchEvents.From", RuleLog.StatusSeconds,
                $"TwitchEvents.From: command={irc.Command}, returns {result.Kind}");
        }
        return result;
    }

    private static TwitchEvent Cleared(string userId)
    {
        TwitchEventKind kind = userId.Length > 0 ? TwitchEventKind.UserCleared : TwitchEventKind.ChatCleared;
        RuleLog.Verbose($"TwitchEvents.Cleared: returns {kind}");
        return About(kind, userId);
    }

    private static TwitchEvent About(TwitchEventKind kind, string subject)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("TwitchEvents.About", RuleLog.StatusSeconds,
                $"TwitchEvents.About: kind={kind}, subject={subject}");
        }
        return new TwitchEvent { Kind = kind, Subject = subject };
    }

    private static ChatMessage Message(IrcMessage irc)
    {
        string name = irc.Tag("display-name");
        var message = new ChatMessage
        {
            Platform = ChatPlatform.Twitch,
            Id = irc.Tag("id"),
            UserId = irc.Tag("user-id"),
            Author = name.Length > 0 ? name : irc.Sender,
            Colour = irc.Tag("color"),
            Text = Plain(irc.Text)
        };
        if (RuleLog.IsOn())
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
        if (RuleLog.IsOn())
        {
            RuleLog.Every("TwitchEvents.Plain", RuleLog.StatusSeconds,
                $"TwitchEvents.Plain: {text.Length} -> {plain.Length} characters");
        }
        return plain;
    }
}
