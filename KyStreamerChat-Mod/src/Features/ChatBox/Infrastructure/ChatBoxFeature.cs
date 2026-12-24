// ChatBoxFeature.cs - shows the messages of all platforms in the chat box, next to Valheim's own chat.

using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KyStreamerChat.Configuration;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     Shows the messages of all platforms in the chat box. It works right after the game updated its own chat
///     (GameChatUpdatePatch), so the two never disagree about which of them is on the screen.
/// </summary>
internal sealed class ChatBoxFeature : IFeature
{
    internal const string FeatureId = "chat-box";
    private readonly IClock _clock;
    private readonly ChatLog _log;
    private bool _running;
    private string _shown = "";
    private int _shownVersion = -1;
    private ChatBoxView _view;
    private bool _withGameLines;

    /// The clock is the one of KyModInstaller: it stands still while the game is paused, and so does the fading.
    internal ChatBoxFeature(ChatLog log, IClock clock)
    {
        _clock = clock;
        _log = log;
        Instance = this;
        ModLog.Verbose($"ChatBoxFeature: made, messages={log.Messages.Count}");
    }

    internal static ChatBoxFeature Instance { get; private set; }

    /// What is on the screen now (test hooks read it).
    internal LayoutPlan Plan { get; private set; }

    /// The box on the screen; null outside a world.
    internal ChatBoxView View => _view != null && _view.Alive ? _view : null;

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(null);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxFeature.IsEnabled", RuleLog.DetailSeconds, $"ChatBoxFeature.IsEnabled: returns " +
                $"{enabled}");
        }
        return enabled;
    }

    public bool Start()
    {
        _running = true;
        ModLog.State("chat box", "stopped", "started", $"layout {ModSettings.Layout.Value}");
        return _running;
    }

    public bool Stop()
    {
        _running = false;
        bool removed = _view != null && _view.Destroy();
        _view = null;
        _shownVersion = -1;
        ModLog.State("chat box", "started", "stopped", $"box removed {removed}");
        return !_running;
    }

    /// Every frame, right after the game's chat updated itself. Returns whether the box is on the screen.
    internal bool AfterGameChat(Chat chat)
    {
        bool shown = false;
        if (_running)
        {
            _view = View ?? NewView(chat);
            Plan = LayoutRules.Plan(ModSettings.Layout.Value, ModSettings.TabView.Value,
                chat.m_chatWindow.gameObject.activeSelf, _view.Typing);
            if (Plan.HideGameChat && chat.m_chatWindow.gameObject.activeSelf)
            {
                chat.Hide(); // runs out the game's own timer: it stays closed from the next frame on
                chat.m_chatWindow.gameObject.SetActive(false);
            }

            shown = Show(Hud.IsUserHidden());
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxFeature.AfterGameChat", RuleLog.DetailSeconds,
                $"ChatBoxFeature.AfterGameChat: running={_running}, shown={shown}, {Plan}");
        }
        return shown;
    }

    /// A new line of the game's own chat; the Tabs layout can show it in the box. Returns how many messages are kept.
    internal int AddGameLine(string line)
    {
        bool inWorld = Player.m_localPlayer != null; // before that the game only writes its help lines
        if (_running && inWorld && line.Length > 0)
        {
            _log.Add(new ChatMessage { Platform = ChatPlatform.Game, Text = line, At = _clock.Now });
        }

        ModLog.Verbose($"ChatBoxFeature.AddGameLine: length={line.Length}, inWorld={inWorld}, running={_running}");
        return _log.Messages.Count;
    }

    private ChatBoxView NewView(Chat chat)
    {
        _shownVersion = -1;
        ChatBoxView view = new(chat);
        ModLog.Verbose($"ChatBoxFeature.NewView: click-through={view.ClickThrough}");
        return view;
    }

    private bool Show(bool hudHidden)
    {
        _log.SetCapacity(ModSettings.MostMessages.Value);
        double age = _clock.Now - ChatLines.NewestAt(_log.Messages, Plan.WithGameLines);
        bool choosing = KyHub.IsOpen; // the player sees what a setting does while the F6 menu is open
        float alpha = choosing ? 1f : FadeRules.Alpha(ModSettings.FadeOut.Value, age);
        bool visible = Plan.ShowStream && !hudHidden && alpha > 0f;
        if (visible)
        {
            Refresh(choosing);
            _view.Place(Plan.AboveGameChat, Wishes(), ModSettings.TextSize.Value, ModSettings.Background.Value);
        }

        bool set = _view.SetAlpha(visible ? alpha : 0f);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxFeature.Show", RuleLog.DetailSeconds,
                $"ChatBoxFeature.Show: visible={visible}, set={set}, alpha={alpha:0.00}, age={age:0.0} s, " +
                $"hudHidden={hudHidden}");
        }
        return visible;
    }

    private bool Refresh(bool choosing)
    {
        bool changed = _shownVersion != _log.Version || _withGameLines != Plan.WithGameLines;
        if (changed)
        {
            _shownVersion = _log.Version;
            _withGameLines = Plan.WithGameLines;
            _shown = ChatLines.Build(_log.Messages, _withGameLines, false);
        }

        string text = _shown.Length == 0 && choosing ? Loc.T("kystreamerchat_box_sample") : _shown;
        if (_view.Text != text)
        {
            _view.SetText(text);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxFeature.Refresh", RuleLog.DetailSeconds,
                $"ChatBoxFeature.Refresh: changed={changed}, version={_shownVersion}, length={text.Length}");
        }
        return changed;
    }

    private static BoxWishes Wishes()
    {
        var wishes = new BoxWishes
        {
            WidthPercent = ModSettings.Width.Value,
            HeightPercent = ModSettings.Height.Value,
            MoveRight = ModSettings.MoveRight.Value,
            MoveUp = ModSettings.MoveUp.Value
        };
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChatBoxFeature.Wishes", RuleLog.DetailSeconds,
                $"ChatBoxFeature.Wishes: width={wishes.WidthPercent} %, height={wishes.HeightPercent} %, " +
                $"right={wishes.MoveRight}, up={wishes.MoveUp}");
        }
        return wishes;
    }
}
