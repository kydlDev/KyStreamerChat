// LeftTasks.cs - takes care of background work nobody waits for any more.

using System.Threading.Tasks;

namespace KyStreamerChat.Core;

/// <summary>
///     Takes care of background work nobody waits for any more. A task whose connection was closed fails; somebody has
///     to look at that, or .NET reports it much later.
/// </summary>
internal static class LeftTasks
{
    /// Returns whether there was still work running.
    internal static bool Leave(Task task)
    {
        bool running = task != null && !task.IsCompleted;
        task?.ContinueWith(t => t.Exception?.Handle(_ => t.IsFaulted), TaskContinuationOptions.OnlyOnFaulted);
        RuleLog.Verbose($"LeftTasks.Leave: still running={running}");
        return running;
    }
}
