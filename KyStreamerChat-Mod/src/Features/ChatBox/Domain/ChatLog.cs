// ChatLog.cs - the messages the chat box can show, newest last.

using System;
using System.Collections.Generic;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>
///     The newest messages of all platforms in the order they arrived. <c>Version</c> goes up with every change, so the
///     box only builds its text again when there is something new.
/// </summary>
internal sealed class ChatLog
{
    internal const int DefaultCapacity = 50;
    private const int MostSupport = 20;
    private readonly List<ChatMessage> _messages = new();
    private readonly List<ChatMessage> _support = new();
    private int _capacity = DefaultCapacity;

    internal IReadOnlyList<ChatMessage> Messages => _messages;

    /// The newest gifts, donations and raids, up to MostSupport of each. They stay here when a busy chat already pushed
    /// them out. Not the subscriptions: they are never pinned, and there can be very many.
    internal IReadOnlyList<ChatMessage> Support => _support;

    internal int Version { get; private set; }

    /// Adds a message and drops the oldest ones over the limit. Returns how many messages are kept.
    internal int Add(ChatMessage message)
    {
        if (message == null)
        {
            throw new ArgumentNullException(nameof(message));
        }

        _messages.Add(message);
        if (message.Support != SupportKind.None && message.Support != SupportKind.Subscribed)
        {
            _support.Add(message);
            bool raid = message.Support == SupportKind.Raid;
            if (_support.FindAll(m => m.Support == SupportKind.Raid == raid).Count > MostSupport)
            {
                _support.RemoveAt(_support.FindIndex(m => m.Support == SupportKind.Raid == raid));
            }
        }

        Version++;
        int dropped = Trim();
        if (RuleLog.Due("ChatLog.Add", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ChatLog.Add", RuleLog.StatusSeconds,
                $"ChatLog.Add: platform={message.Platform}, length={message.Text.Length}, kept={_messages.Count}, " +
                $"dropped={dropped}");
        }

        return _messages.Count;
    }

    /// Is this gift kept already? Kick tells a big gift in several parts with the same id.
    internal bool Has(ChatPlatform platform, string id)
    {
        bool has = id.Length > 0 && _support.Exists(m => m.Platform == platform && m.Id == id);
        RuleLog.Verbose($"ChatLog.Has: platform={platform}, id={id}, returns {has}");
        return has;
    }

    /// Keeps at most <c>capacity</c> messages from now on. Returns how many were dropped by it.
    internal int SetCapacity(int capacity)
    {
        _capacity = Math.Max(1, capacity);
        int dropped = Trim();
        if (RuleLog.Due("ChatLog.SetCapacity", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ChatLog.SetCapacity", RuleLog.StatusSeconds,
                $"ChatLog.SetCapacity: capacity={_capacity}, dropped={dropped}");
        }

        return dropped;
    }

    /// A moderator deleted one message. Returns how many left the box.
    internal int RemoveMessage(ChatPlatform platform, string id)
    {
        int removed = Remove(m => m.Platform == platform && m.Id == id);
        RuleLog.Verbose($"ChatLog.RemoveMessage: platform={platform}, id={id}, removed={removed}");
        return removed;
    }

    /// A user was banned or timed out: all of the user's messages go. Returns how many left the box.
    internal int RemoveUser(ChatPlatform platform, string userId)
    {
        int removed = Remove(m => m.Platform == platform && m.UserId == userId);
        RuleLog.Verbose($"ChatLog.RemoveUser: platform={platform}, removed={removed}");
        return removed;
    }

    /// The whole chat of a platform was cleared or switched off. Returns how many left the box.
    internal int RemovePlatform(ChatPlatform platform)
    {
        int removed = Remove(m => m.Platform == platform);
        RuleLog.Verbose($"ChatLog.RemovePlatform: platform={platform}, removed={removed}");
        return removed;
    }

    private int Remove(Predicate<ChatMessage> gone)
    {
        int removed = _messages.RemoveAll(gone);
        int support = _support.RemoveAll(gone);
        if (removed + support > 0)
        {
            Version++;
        }

        RuleLog.Verbose($"ChatLog.Remove: removed={removed}, kept={_messages.Count}, version={Version}");
        return removed;
    }

    private int Trim()
    {
        int over = Math.Max(0, _messages.Count - _capacity);
        if (over > 0)
        {
            _messages.RemoveRange(0, over);
            Version++;
        }

        if (RuleLog.Due("ChatLog.Trim", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ChatLog.Trim", RuleLog.StatusSeconds, $"ChatLog.Trim: dropped={over}, limit={_capacity}");
        }

        return over;
    }
}
