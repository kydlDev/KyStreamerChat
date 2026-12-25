// ChatBoxFeature.cs - shows the messages of all platforms in the chat box, next to Valheim's own chat.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KyStreamerChat.Configuration;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;
using KyStreamerChat.Features.Emotes.Infrastructure;
using KyStreamerChat.Presentation.Hub;
using UnityEngine;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     Shows the messages of all platforms in the chat box. It works right after the game updated its own chat
///     (GameChatUpdatePatch), so the two never disagree about which of them is on the screen.
/// </summary>
internal sealed class ChatBoxFeature : IFeature
{
    internal const string FeatureId = "chat-box";
    private const float Percent = 100f;

    // a busy chat brings many messages a second; nobody can read a text that changes more often than this
    private const double SecondsBetweenTexts = 0.25d;
    private readonly IClock _clock;
    private readonly EmoteFeature _emotes;
    private readonly ChatLog _log;
    private bool _behind;
    private int _leftOut;
    private double _nextTextAt;
    private string _pinned = "";
    private IReadOnlyList<ChatMessage> _pins = Array.Empty<ChatMessage>();
    private bool _running;
    private string _shown = "";
    private (int, int, int, int, bool, bool, bool, float) _shownState;
    private ChatBoxView _view;

    /// The clock is the one of KyModInstaller: it stands still while the game is paused, and so does the fading.
    internal ChatBoxFeature(ChatLog log, IClock clock, EmoteFeature emotes)
    {
        _emotes = emotes;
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
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.IsEnabled", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxFeature.IsEnabled", RuleLog.DetailSeconds, $"ChatBoxFeature.IsEnabled: returns " +
                                                                            $"{enabled}");
        }

        return enabled;
    }

    public bool Start()
    {
        _running = true;
        StatusPage.Add();
        ModLog.State("chat box", "stopped", "started", $"layout {ModSettings.Layout.Value}");
        return _running;
    }

    public bool Stop()
    {
        _running = false;
        StatusPage.Remove();
        bool removed = _view != null && _view.Destroy();
        _view = null;
        _shownState = default;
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

        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.AfterGameChat", RuleLog.DetailSeconds))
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
        _shownState = default;
        ChatBoxView view = new(chat, _emotes.Pictures);
        ModLog.Verbose($"ChatBoxFeature.NewView: click-through={view.ClickThrough}");
        return view;
    }

    private bool Show(bool hudHidden)
    {
        _log.SetCapacity(ModSettings.MostMessages.Value);
        _emotes.Pictures.Tick(); // here, because the moderator's badge is also shown while the emotes are off
        double age = _clock.Now - ChatLines.NewestAt(_log.Messages, Plan.WithGameLines);
        bool choosing = KyHub.IsOpen; // the player sees what a setting does while the F6 menu is open
        float alpha = choosing ? 1f : FadeRules.Alpha(ModSettings.FadeOut.Value, age);
        bool visible = Plan.ShowStream && !hudHidden && alpha > 0f;
        if (visible)
        {
            bool changed = Refresh(choosing);
            // in the layout Tabs both chats share the box: there its height decides
            _view.SetRows(ModSettings.Layout.Value == ChatLayout.Tabs ? 0 : ModSettings.Rows.Value);
            _view.Place(Plan.AboveGameChat, Wishes(), ModSettings.TextSize.Value,
                (ModSettings.Background.Value, ModSettings.NameBackground.Value, ModSettings.MentionHighlight.Value,
                    ModSettings.Donations.Highlight.Value, ModSettings.Raids.Highlight.Value));
            _view.Arrange(EmoteSize(), _clock.Now, choosing);
            Pin(changed);
        }

        bool set = _view.SetAlpha(visible ? alpha : 0f);
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Show", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxFeature.Show", RuleLog.DetailSeconds,
                $"ChatBoxFeature.Show: visible={visible}, set={set}, alpha={alpha:0.00}, age={age:0.0} s, " +
                $"hudHidden={hudHidden}");
        }

        return visible;
    }

    private bool Refresh(bool choosing)
    {
        int most = _view.RowsThatFit + 1; // the one above the edge shows that there is more
        // not the game's clock: it stands still while the game is paused
        double now = Time.realtimeSinceStartupAsDouble;
        (int, int, int, int, bool, bool, bool, float) state = (most, _log.Version, _emotes.Book.Version,
            _emotes.Pictures.Version, Plan.WithGameLines, ModSettings.AnimatedEmotes.Value, ModSettings.Icons.Value,
            EmoteSize());
        bool changed = _shownState != state && now >= _nextTextAt;
        _behind = _shownState != state && !changed;
        if (changed)
        {
            _shownState = state;
            _nextTextAt = now + SecondsBetweenTexts;
            _emotes.Pictures.BeginText();
            IReadOnlyList<ChatMessage> newest = NewestMessages.Take(_log.Messages, Plan.WithGameLines, most);
            _leftOut = NewestMessages.LeftOut(_log.Messages, newest);
            _shown = _view.Writable(ChatLines.Build(newest, Plan.WithGameLines,
                ModSettings.Icons.Value ? Icons : null, Said, Support));
        }

        string text = _shown.Length == 0 && choosing ? Loc.T("kystreamerchat_box_sample") : _shown;
        if (_view.Text != text)
        {
            _view.SetText(text);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Refresh", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxFeature.Refresh", RuleLog.DetailSeconds,
                $"ChatBoxFeature.Refresh: changed={changed}, state={_shownState}, length={text.Length}");
        }

        return changed;
    }

    // after Arrange, which knows what left the box; not while the box is behind: a new gift is on its way into it
    private void Pin(bool changed)
    {
        double now = _clock.Now;
        int hidden = _leftOut + _view.Hidden;
        IReadOnlyList<ChatMessage> pins = _behind
            ? _pins
            : PinRules.Choose(_log, true, hidden, now, ModSettings.Raids.PinnedFor)
                .Concat(PinRules.Choose(_log, false, hidden, now, ModSettings.Donations.PinnedFor)).ToList();
        if (changed || !pins.SequenceEqual(_pins))
        {
            _pins = pins;
            _pinned = _view.Writable(ChatLines.Build(pins, false, ModSettings.Icons.Value ? Icons : null, Said,
                Support));
        }

        _view.Pin(_pinned, EmoteSize(), now,
            (ModSettings.Background.Value, ModSettings.NameBackground.Value, ModSettings.Donations.Highlight.Value,
                ModSettings.Raids.Highlight.Value));
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Pin", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxFeature.Pin", RuleLog.DetailSeconds, $"ChatBoxFeature.Pin: pins={pins.Count}");
        }
    }

    private string Icons(ChatMessage message)
    {
        string badge = message.IsModerator ? EmoteText.Icon(_emotes.Pictures.Moderator()) : "";
        string icons = Drawn(IconOf(message.Platform)) + (badge.Length > 0 ? badge + " " : "");
        icons += message.IsSubscriber ? Drawn(ChatIcon.Subscriber) : "";
        bool gave = message.Support != SupportKind.None && message.Support != SupportKind.Subscribed;
        if (gave)
        {
            icons += Drawn(message.Support == SupportKind.Raid ? ChatIcon.Raid : ChatIcon.Thanks);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Icons", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxFeature.Icons", RuleLog.StatusSeconds,
                $"ChatBoxFeature.Icons: {message.Platform}, moderator={message.IsModerator}, " +
                $"subscriber={message.IsSubscriber}, gave={gave}");
        }

        return icons;
    }

    private static ChatIcon IconOf(ChatPlatform platform)
    {
        ChatIcon icon = platform switch
        {
            ChatPlatform.YouTube => ChatIcon.YouTube,
            ChatPlatform.Kick => ChatIcon.Kick,
            _ => ChatIcon.Twitch
        };
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.IconOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxFeature.IconOf", RuleLog.StatusSeconds,
                $"ChatBoxFeature.IconOf: {platform}, returns {icon}");
        }

        return icon;
    }

    // room for one of the mod's own icons, and a space behind it
    private string Drawn(ChatIcon icon)
    {
        string room = EmoteText.Icon(_emotes.Pictures.Icon(icon)) + " ";
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Drawn", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxFeature.Drawn", RuleLog.StatusSeconds,
                $"ChatBoxFeature.Drawn: {icon}, length={room.Length}");
        }

        return room;
    }

    private static string Support(ChatMessage message)
    {
        string text = Loc.T(SupportText.Key(message)).Replace("{1}", message.Platform.ToString())
            .Replace("{0}", SupportText.Value(message));
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Support", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxFeature.Support", RuleLog.StatusSeconds, $"ChatBoxFeature.Support: {text}");
        }

        return text;
    }

    private string Said(ChatMessage message)
    {
        string said = TextCleaner.Tidy(message.Text);
        bool pictures = ModSettings.FeatureOn(ModSettings.EnableEmotes);
        string written = EmoteText.Write(said, EmoteSize(),
            word => pictures ? _emotes.Pictures.Find(word, message, ModSettings.AnimatedEmotes.Value) : null);
        // a picture made of dots: the streamer sees that somebody wrote something
        bool nothingLeft = said.Length > 0 && string.IsNullOrWhiteSpace(_view.Writable(written));
        written = nothingLeft ? Loc.T("kystreamerchat_box_not_drawable") : written;
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Said", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChatBoxFeature.Said", RuleLog.StatusSeconds,
                $"ChatBoxFeature.Said: length {said.Length} -> {written.Length}");
        }

        return written;
    }

    private static float EmoteSize()
    {
        float size = ModSettings.EmoteSize.Value / Percent;
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.EmoteSize", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxFeature.EmoteSize", RuleLog.DetailSeconds, $"ChatBoxFeature.EmoteSize: {size}");
        }

        return size;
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
        if (RuleLog.IsOn() && ModLog.IsDue("ChatBoxFeature.Wishes", RuleLog.DetailSeconds))
        {
            ModLog.Every("ChatBoxFeature.Wishes", RuleLog.DetailSeconds,
                $"ChatBoxFeature.Wishes: width={wishes.WidthPercent} %, height={wishes.HeightPercent} %, " +
                $"right={wishes.MoveRight}, up={wishes.MoveUp}");
        }

        return wishes;
    }
}
