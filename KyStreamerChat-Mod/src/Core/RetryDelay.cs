// RetryDelay.cs - how long a lost connection waits before the next try.

using System;
using KydlCore.Core;

namespace KyStreamerChat.Core;

/// <summary>
///     Every failed try doubles the wait up to a minute, so a service that is down is not flooded with new connections;
///     a connection that worked starts again with the short wait.
/// </summary>
internal sealed class RetryDelay
{
    internal const double FirstSeconds = 2d;
    internal const double MostSeconds = 60d;
    private const double Growth = 2d;
    private double _next = FirstSeconds;

    /// The wait before the next try, in seconds.
    internal double Next()
    {
        double wait = _next;
        _next = Math.Min(MostSeconds, _next * Growth);
        RuleLog.Verbose($"RetryDelay.Next: returns {wait} s, after that {_next} s");
        return wait;
    }

    /// The connection works: the next failure waits the short time again. Returns that time in seconds.
    internal double Reset()
    {
        _next = FirstSeconds;
        RuleLog.Verbose($"RetryDelay.Reset: next wait {_next} s");
        return _next;
    }
}
