// ModTestHooks.cs - the DrakesTestLab hooks of the KyStreamerChat suite.

using KydlCore.Common;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.Emotes.Infrastructure;
using KyStreamerChat.Features.Twitch.Infrastructure;

namespace KyStreamerChat.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/KyStreamerChat. A hook is a static method
///     with [TestHook("name")]; DrakesTestLab finds it by the attribute's NAME (the mod has no reference to it). Hooks
///     call the REAL code paths, never a copy of a rule: a chat line of a test goes the same way as a line that came
///     over the network. Reads return short values a suite compares with expect / contains / notContains / regex.
/// </summary>
internal static class ModTestHooks
{
    private const string NoBox = "no box";

    /// Every test starts here: the player on the open arena spot 70 m from the lab start, facing +z, god mode on.
    [TestHook("KyStreamerChat.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
    [TestHook("KyStreamerChat.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// Is the feature running (FeatureRegistry state after its Enable switches)?
    [TestHook("KyStreamerChat.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }

    /// Hands a raw Twitch line to the mod, as if it had just arrived. Returns what the mod made of it.
    [TestHook("KyStreamerChat.twitch.line")]
    private static string TwitchLine(string line)
    {
        return TwitchFeature.Instance.Handle(line).ToString();
    }

    /// The Twitch connection: "Open #name room=123", "Closed # room=...", "Failed ...".
    [TestHook("KyStreamerChat.twitch.status")]
    private static string TwitchStatus()
    {
        return TwitchFeature.Instance.Status;
    }

    /// How many emotes of BTTV, 7TV and FFZ the mod knows now.
    [TestHook("KyStreamerChat.emotes.count")]
    private static int EmoteCount()
    {
        return EmoteFeature.Instance.Book.Count;
    }

    /// How many emote pictures the chat box draws now.
    [TestHook("KyStreamerChat.emotes.shown")]
    private static int EmotesShown()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : ChatBoxFeature.Instance.View.Emotes;
    }

    /// The text the chat box holds now.
    [TestHook("KyStreamerChat.box.text")]
    private static string BoxText()
    {
        ChatBoxView view = ChatBoxFeature.Instance.View;
        string text = view == null ? NoBox : view.Text;
        return text.Length == 0 ? "<empty>" : text;
    }

    /// Is the box on the screen, and which chats does the plan show?
    [TestHook("KyStreamerChat.box.state")]
    private static string BoxState()
    {
        ChatBoxFeature box = ChatBoxFeature.Instance;
        return box.View == null ? NoBox : $"visible={box.View.OnScreen}, {box.Plan}";
    }

    /// Nothing of the box can be hit by the mouse.
    [TestHook("KyStreamerChat.box.clickThrough")]
    private static bool BoxClickThrough()
    {
        return ChatBoxFeature.Instance.View != null && ChatBoxFeature.Instance.View.ClickThrough;
    }
}
