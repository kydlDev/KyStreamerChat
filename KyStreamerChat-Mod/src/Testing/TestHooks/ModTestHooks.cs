// ModTestHooks.cs - the DrakesTestLab hooks of the KyStreamerChat suite.

using System;
using System.Text;
using KydlCore.Common;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Features.Emotes.Infrastructure;
using KyStreamerChat.Features.Kick.Infrastructure;
using KyStreamerChat.Features.Twitch.Infrastructure;
using KyStreamerChat.Features.YouTube.Domain;
using KyStreamerChat.Features.YouTube.Infrastructure;
using KyStreamerChat.Presentation.Hub;
using UnityEngine;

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

    /// Hands a raw message of Kick's chat line to the mod. Returns what the mod made of it.
    [TestHook("KyStreamerChat.kick.line")]
    private static string KickLine(string line)
    {
        return KickFeature.Instance.Handle(line).ToString();
    }

    /// Hands a part of a YouTube chat to the mod. Returns how many new events were in it.
    [TestHook("KyStreamerChat.youtube.part")]
    private static int YouTubePart(string part)
    {
        return YouTubeFeature.Instance.Take(YouTubeChat.Read(Encoding.UTF8.GetBytes(part)));
    }

    /// Hands a live message of 7TV or BTTV to the mod. Returns how many emotes changed.
    [TestHook("KyStreamerChat.emotes.news")]
    private static int EmoteNews(string service, string message)
    {
        return EmoteFeature.Instance.Hear((EmoteService)Enum.Parse(typeof(EmoteService), service), message);
    }

    /// The state of the emotes: how many, and the lines to 7TV and BTTV.
    [TestHook("KyStreamerChat.emotes.status")]
    private static string EmoteStatus()
    {
        return EmoteFeature.Instance.Status;
    }

    /// The YouTube chat, same form as the Twitch one.
    [TestHook("KyStreamerChat.youtube.status")]
    private static string YouTubeStatus()
    {
        return YouTubeFeature.Instance.Status;
    }

    /// The Kick chat, same form as the Twitch one.
    [TestHook("KyStreamerChat.kick.status")]
    private static string KickStatus()
    {
        return KickFeature.Instance.Status;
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

    /// Is this word an emote of BTTV, 7TV or FFZ now?
    [TestHook("KyStreamerChat.emotes.knows")]
    private static bool KnowsEmote(string word)
    {
        return EmoteFeature.Instance.Book.Find(word) != null;
    }

    /// How many emote pictures the chat box draws now.
    [TestHook("KyStreamerChat.emotes.shown")]
    private static int EmotesShown()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : ChatBoxFeature.Instance.View.Emotes;
    }

    /// How many names have a dark plate behind them now.
    [TestHook("KyStreamerChat.box.names")]
    private static int NamesShown()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : ChatBoxFeature.Instance.View.Names;
    }

    /// How many messages for the streamer have a golden strip behind them now.
    [TestHook("KyStreamerChat.box.forStreamer")]
    private static int ForStreamerShown()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : ChatBoxFeature.Instance.View.ForStreamer;
    }

    /// How many subscriptions, gifts and donations are shown now.
    [TestHook("KyStreamerChat.box.support")]
    private static int SupportShown()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : ChatBoxFeature.Instance.View.Support;
    }

    /// How many raids are shown now.
    [TestHook("KyStreamerChat.box.raids")]
    private static int RaidsShown()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : ChatBoxFeature.Instance.View.Raids;
    }

    /// How many gifts, donations and raids are pinned above the box now.
    [TestHook("KyStreamerChat.box.pins")]
    private static int PinsShown()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : ChatBoxFeature.Instance.View.Pins;
    }

    /// The height of the box, in the units of the game's menus.
    [TestHook("KyStreamerChat.box.height")]
    private static int BoxHeight()
    {
        return ChatBoxFeature.Instance.View == null ? 0 : (int)ChatBoxFeature.Instance.View.Height;
    }

    /// What the Status page of the F6 menu says now.
    [TestHook("KyStreamerChat.statusPage")]
    private static string StatusPageText()
    {
        return StatusPage.Build().State;
    }

    /// Writes into the log how often the memory was cleaned up so far: two of these lines say what a while costs.
    [TestHook("KyStreamerChat.memory")]
    private static string Memory(string label)
    {
        string state = $"{label}: collections={GC.CollectionCount(0)}, used={GC.GetTotalMemory(false) / 1048576} MB, " +
                       $"at {Time.realtimeSinceStartup:0.0} s";
        ModLog.Info("Memory " + state);
        return state;
    }

    /// The text the chat box holds now.
    [TestHook("KyStreamerChat.box.text")]
    private static string BoxText()
    {
        ChatBoxView view = ChatBoxFeature.Instance.View;
        string text = view == null ? NoBox : view.Text;
        return text.Length == 0 ? "<empty>" : text;
    }

    /// How many characters of the box the font of the game cannot draw (each would be a box and a warning).
    [TestHook("KyStreamerChat.box.missing")]
    private static int MissingCharacters()
    {
        ChatBoxView view = ChatBoxFeature.Instance.View;
        return view == null ? -1 : view.Missing(view.Text);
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
