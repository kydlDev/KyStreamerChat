// EmoteNews.cs - listens to a service that tells at once when a channel gets or loses an emote.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyStreamerChat.Core;
using KyStreamerChat.Integrations.Network;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     Listens to a service that tells at once when a channel gets or loses an emote. Without a channel to listen for
///     there is no connection. When the line is lost it comes back by itself; until then the lists, which are loaded
///     again every few minutes, bring the new emotes.
/// </summary>
internal sealed class EmoteNews
{
    private readonly string _address;
    private readonly SocketLink _line;
    private readonly ConnectionWatch _watch;
    private string[] _asks = Array.Empty<string>();

    internal EmoteNews(string name, string address, double longestSilence)
    {
        _address = address;
        _line = new SocketLink(name);
        _watch = new ConnectionWatch(longestSilence);
        ModLog.Verbose($"EmoteNews: {name} at {address}");
    }

    internal ConnectionState State => _line.State;

    /// Which channels to listen for, as the messages the service wants. Returns whether that changed.
    internal bool Want(string[] asks, double now)
    {
        bool changed = !asks.SequenceEqual(_asks);
        if (changed)
        {
            _asks = asks;
            _line.Close();
            _watch.StartOver(now);
        }

        if (RuleLog.IsOn() && ModLog.IsDue($"EmoteNews.Want {_address}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"EmoteNews.Want {_address}", RuleLog.DetailSeconds,
                $"EmoteNews.Want: {_address}, channels={asks.Length}, changed={changed}");
        }

        return changed;
    }

    /// Every frame. Returns the messages that arrived.
    internal IReadOnlyList<string> Tick(double now)
    {
        IReadOnlyList<string> messages = _line.Tick();
        if (messages.Count > 0)
        {
            _watch.Heard(now);
            _watch.Worked();
        }

        if (IsLost(now))
        {
            _line.Close();
            _watch.Lost(now);
        }

        if (_asks.Length > 0 && _line.State == ConnectionState.Closed && _watch.MayOpen(now))
        {
            _watch.Opening(now);
            _line.Open(_address);
            Array.ForEach(_asks, ask => _line.Send(ask));
        }

        if (RuleLog.IsOn() && ModLog.IsDue($"EmoteNews.Tick {_address}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"EmoteNews.Tick {_address}", RuleLog.DetailSeconds,
                $"EmoteNews.Tick: {_address}, state={State}, messages={messages.Count}");
        }

        return messages;
    }

    // it failed, or it says nothing for too long
    private bool IsLost(double now)
    {
        bool running = State == ConnectionState.Opening || State == ConnectionState.Open;
        bool lost = State == ConnectionState.Failed || (running && _watch.IsSilent(now));
        if (RuleLog.IsOn() && ModLog.IsDue($"EmoteNews.IsLost {_address}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"EmoteNews.IsLost {_address}", RuleLog.DetailSeconds,
                $"EmoteNews.IsLost: {_address}, state={State}, returns {lost}");
        }

        return lost;
    }
}
