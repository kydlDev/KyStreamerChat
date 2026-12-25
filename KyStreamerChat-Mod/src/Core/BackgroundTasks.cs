// BackgroundTasks.cs - follows a background task that has no answer.

using System.Threading.Tasks;

namespace KyStreamerChat.Core;

/// <summary>Follows a background task that has no answer, only an end.</summary>
internal static class BackgroundTasks
{
    internal static BackgroundWork<bool> Follow(Task task)
    {
        var work = new BackgroundWork<bool>(Finish(task));
        RuleLog.Verbose($"BackgroundTasks.Follow: over at once={work.IsOver}");
        return work;
    }

    private static async Task<bool> Finish(Task task)
    {
        await task.ConfigureAwait(false);
        RuleLog.Verbose($"BackgroundTasks.Finish: {task.Status}");
        return task.Status == TaskStatus.RanToCompletion;
    }
}
