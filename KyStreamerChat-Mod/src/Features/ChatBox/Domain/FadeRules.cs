// FadeRules.cs - how visible the chat box is, by the age of the newest message.

using System;

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>How visible the chat box is, by the age of the newest message.</summary>
internal static class FadeRules
{
    internal const double FadeSeconds = 1.5d;

    /// 1 = fully visible, 0 = gone. <c>age</c> is the time since the newest message in seconds.
    internal static float Alpha(FadeDelay delay, double age)
    {
        double left = 1d - (age - (int)delay) / FadeSeconds;
        double alpha = delay == FadeDelay.AlwaysVisible ? 1d : Math.Max(0d, Math.Min(1d, left));
        if (RuleLog.Due("FadeRules.Alpha", RuleLog.HotSeconds))
        {
            RuleLog.Every("FadeRules.Alpha", RuleLog.HotSeconds,
                $"FadeRules.Alpha: returns {alpha:0.00} - delay={delay}, age={age:0.0} s");
        }

        return (float)alpha;
    }
}
