// ConnectionWatch.cs - decides when a connection counts as dead and when the next one may be tried.

namespace KyStreamerChat.Core;

/// <summary>
///     Decides when a connection counts as dead (nothing was heard for too long) and when the next one may be tried.
///     All times are seconds of the mod's clock.
/// </summary>
internal sealed class ConnectionWatch
{
    internal const double LongestOpening = 30d;
    private readonly double _longestSilence;
    private readonly RetryDelay _retry = new();
    private double _heardAt;
    private bool _opening;

    internal ConnectionWatch(double longestSilence)
    {
        _longestSilence = longestSilence;
        RuleLog.Verbose($"ConnectionWatch: longest silence {longestSilence} s");
    }

    /// When the next connection may be tried.
    internal double RetryAt { get; private set; }

    /// A new connection is being made.
    internal void Opening(double now)
    {
        _heardAt = now;
        _opening = true;
        RuleLog.Verbose($"ConnectionWatch.Opening: at {now:0.0} s");
    }

    /// The other side said something.
    internal void Heard(double now)
    {
        _heardAt = now;
        _opening = false;
        if (RuleLog.Due("ConnectionWatch.Heard", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ConnectionWatch.Heard", RuleLog.DetailSeconds, $"ConnectionWatch.Heard: at {now:0.0} s");
        }
    }

    /// The connection does what it should: the next failure waits only a short time again.
    internal void Worked()
    {
        RuleLog.Verbose($"ConnectionWatch.Worked: next wait {_retry.Reset()} s");
    }

    internal bool IsSilent(double now)
    {
        bool silent = now - _heardAt > (_opening ? LongestOpening : _longestSilence);
        if (RuleLog.Due("ConnectionWatch.IsSilent", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ConnectionWatch.IsSilent", RuleLog.DetailSeconds,
                $"ConnectionWatch.IsSilent: returns {silent}, opening={_opening}, heard {now - _heardAt:0.0} s ago");
        }

        return silent;
    }

    /// The connection is lost. Returns the seconds until the next try.
    internal double Lost(double now)
    {
        double wait = _retry.Next();
        RetryAt = now + wait;
        RuleLog.Verbose($"ConnectionWatch.Lost: next try in {wait} s");
        return wait;
    }

    internal bool MayOpen(double now)
    {
        bool may = now >= RetryAt;
        if (RuleLog.Due("ConnectionWatch.MayOpen", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ConnectionWatch.MayOpen", RuleLog.DetailSeconds,
                $"ConnectionWatch.MayOpen: returns {may}, in {RetryAt - now:0.0} s");
        }

        return may;
    }

    /// Another channel: everything starts from the beginning, at once.
    internal void StartOver(double now)
    {
        _retry.Reset();
        RetryAt = now;
        RuleLog.Verbose($"ConnectionWatch.StartOver: at {now:0.0} s");
    }
}
