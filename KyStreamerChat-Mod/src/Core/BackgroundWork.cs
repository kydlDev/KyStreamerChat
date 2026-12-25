// BackgroundWork.cs - work in the background the game thread only looks at, it never waits for it.

using System;
using System.Threading.Tasks;

namespace KyStreamerChat.Core;

/// <summary>
///     Work in the background. The game thread asks every frame whether it is over and then takes the answer or the
///     problem; it never waits. A problem is always looked at here, also when nobody asks for the work any more.
/// </summary>
/// <typeparam name="T">What the work brings.</typeparam>
internal sealed class BackgroundWork<T>
{
    private readonly object _gate = new();
    private Action<T> _cleanUp;
    private bool _over;

    internal BackgroundWork(Task<T> task)
    {
        _ = Follow(task);
        RuleLog.Verbose($"BackgroundWork: over at once={IsOver}");
    }

    internal bool IsOver
    {
        get
        {
            lock (_gate)
            {
                return _over;
            }
        }
    }

    /// What it brought, once it is over without a problem.
    internal T Answer { get; private set; }

    /// Why it failed; null while it runs and when it worked.
    internal Exception Problem { get; private set; }

    /// Nobody needs the answer any more: <c>cleanUp</c> gets it, now or when it comes. Returns whether that was now.
    internal bool Leave(Action<T> cleanUp)
    {
        bool now;
        lock (_gate)
        {
            _cleanUp = cleanUp;
            now = _over && Problem == null;
        }

        if (now)
        {
            cleanUp(Answer);
        }

        RuleLog.Verbose($"BackgroundWork.Leave: cleaned up now={now}");
        return now;
    }

    private async Task Follow(Task<T> task)
    {
        T answer = default;
        Exception problem = null;
        try
        {
            answer = await task.ConfigureAwait(false);
        }
        catch (Exception ex) // whatever it is: the game thread gets it and decides what it means
        {
            problem = ex;
            RuleLog.Verbose($"BackgroundWork.Follow: failed - {ex.GetType().FullName}: {ex.Message}");
        }

        Action<T> cleanUp;
        lock (_gate)
        {
            (Answer, Problem, _over) = (answer, problem, true);
            cleanUp = _cleanUp;
        }

        if (problem == null)
        {
            cleanUp?.Invoke(answer);
        }
    }
}
