// FrameRunner.cs - calls a feature once per frame, in the menu and in a world.

using System;
using KydlCore.Common;
using UnityEngine;

namespace KyStreamerChat.Integrations.Unity;

/// <summary>Calls a feature once per frame for as long as the feature runs, in the menu and in a world.</summary>
internal sealed class FrameRunner : MonoBehaviour
{
    private Action _onFrame;

    private void Update()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("FrameRunner.Update", RuleLog.DetailSeconds))
        {
            ModLog.Every("FrameRunner.Update", RuleLog.DetailSeconds, $"FrameRunner.Update: " +
                                                                      $"running={_onFrame != null}");
        }

        _onFrame?.Invoke();
    }

    internal static FrameRunner Create(string objectName, Action onFrame)
    {
        var holder = new GameObject(objectName);
        DontDestroyOnLoad(holder);
        FrameRunner runner = holder.AddComponent<FrameRunner>();
        runner._onFrame = onFrame;
        ModLog.Verbose($"FrameRunner.Create: {objectName}");
        return runner;
    }

    /// No more calls from now on. Returns that check.
    internal bool Stop()
    {
        _onFrame = null;
        ModLog.Verbose($"FrameRunner.Stop: {name}");
        Destroy(gameObject);
        ModLog.Verbose($"FrameRunner.Stop: calls ended={_onFrame == null}");
        return _onFrame == null;
    }
}
