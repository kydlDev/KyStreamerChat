// ModSettings.cs - the player config entries and the dev-only Tunable values of the mod.

using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
internal static class ModSettings
{
    private const int DefaultTextSize = 18, LeastTextSize = 10, MostTextSize = 48;
    private const int LeastPercent = 30, MostPercent = 400;
    private const int MostAcross = 1920, MostUp = 1080;
    private const int Opaque = 100, DefaultBackground = 40, DefaultNameBackground = 60, DefaultHighlight = 45;
    private const int DefaultSupport = 60, MostRows = 50;
    private const int DefaultPin = 30, ShortestPin = 5, LongestPin = 300;
    private const int DefaultEmoteSize = 140, LeastEmoteSize = 50, MostEmoteSize = 300;
    private const int LeastMessages = 5, MostKept = 200;

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    internal static ConfigEntry<bool> EnableTwitch { get; private set; }
    internal static ConfigEntry<bool> EnableYouTube { get; private set; }
    internal static ConfigEntry<bool> EnableKick { get; private set; }
    internal static ConfigEntry<bool> EnableEmotes { get; private set; }

    // [Chat Box]
    internal static ConfigEntry<ChatLayout> Layout { get; private set; }
    internal static ConfigEntry<ChatView> TabView { get; private set; }
    internal static ConfigEntry<FadeDelay> FadeOut { get; private set; }
    internal static ConfigEntry<int> TextSize { get; private set; }
    internal static ConfigEntry<int> Width { get; private set; }
    internal static ConfigEntry<int> Height { get; private set; }
    internal static ConfigEntry<int> MoveRight { get; private set; }
    internal static ConfigEntry<int> MoveUp { get; private set; }
    internal static ConfigEntry<int> Background { get; private set; }
    internal static ConfigEntry<int> NameBackground { get; private set; }
    internal static ConfigEntry<int> MentionHighlight { get; private set; }
    internal static ConfigEntry<int> Rows { get; private set; }
    internal static ConfigEntry<bool> HideBots { get; private set; }
    internal static ConfigEntry<string> HiddenNames { get; private set; }
    internal static ConfigEntry<int> MostMessages { get; private set; }
    internal static ConfigEntry<bool> Icons { get; private set; }

    // [Donations]: subscriptions, gifts and donations
    internal static AlertSettings Donations { get; private set; }

    // [Raids]
    internal static AlertSettings Raids { get; private set; }

    // [Emotes]
    internal static ConfigEntry<bool> AnimatedEmotes { get; private set; }
    internal static ConfigEntry<int> EmoteSize { get; private set; }

    // [Twitch]
    internal static ConfigEntry<string> TwitchChannel { get; private set; }

    // [YouTube]
    internal static ConfigEntry<string> YouTubeChannel { get; private set; }

    // [Kick]
    internal static ConfigEntry<string> KickChannel { get; private set; }

    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// The gate of one feature (IFeature.IsEnabled): Enable Mod AND its own [General] Enable {Feature} (null = a mod
    /// with one feature: Enable Mod only). Read at call time, never cached, so a config change applies at once.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        bool on = FeatureRules.IsOn(On, ownEnable == null || ownEnable.Value);
        if (RuleLog.IsOn() && ModLog.IsDue("ModSettings.FeatureOn", RuleLog.DetailSeconds))
        {
            ModLog.Every("ModSettings.FeatureOn", RuleLog.DetailSeconds,
                $"ModSettings.FeatureOn: returns {on} - enableMod={On}, " +
                $"own={(ownEnable == null ? "<none>" : ownEnable.Value.ToString())}");
        }

        return on;
    }

    /// Expected outcome: every player entry is bound (returns that check).
    internal static bool Bind(ConfigFile c)
    {
        string[]
            savedLines =
                ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        // a setting that moves or gets another name later keeps the player's value: the default of the new entry is
        // then KyMovedSettings.Old(c, true, "Old section", "Old key")
        EnableMod = c.Bind("General", "Enable Mod", true,
            ConfigOrder.First(
                "Switches the whole mod on / off while playing. Off: no effects from this mod; things already built " +
                "stay in the world."));
        EnableTwitch = c.Bind("General", "Enable Twitch", true,
            "Shows the chat of the Twitch channel you typed in the Twitch settings.");
        EnableYouTube = c.Bind("General", "Enable YouTube", true,
            "Shows the live chat of the YouTube channel you typed in the YouTube settings.");
        EnableKick = c.Bind("General", "Enable Kick", true,
            "Shows the chat of the Kick channel you typed in the Kick settings.");
        EnableEmotes = c.Bind("General", "Enable Emotes", true,
            "Shows the emotes of BTTV, 7TV and FFZ as pictures. Off: their words are shown.");
        BindChatBox(c);
        Donations = BindAlert(c, "Donations",
            "Shows when somebody subscribes, gifts subscriptions or donates: money, bits, Kicks and gifts. For " +
            "gifted subscriptions only the number is shown, not everybody who got one.", "purple", "gift or donation");
        Raids = BindAlert(c, "Raids",
            "Shows when another streamer raids the channel: who, on which platform and with how many viewers.",
            "orange", "raid");
        AnimatedEmotes = c.Bind("Emotes", "Animated", true, "Emotes that can move do so. Off: they stand still.");
        EmoteSize = c.Bind("Emotes", "Size", DefaultEmoteSize,
            Range("The height of an emote in percent of the text size.", LeastEmoteSize, MostEmoteSize));
        TwitchChannel = c.Bind("Twitch", "Channel", "",
            "The name of the Twitch channel whose chat is shown, for example mychannel. No login is needed. Empty: " +
            "no Twitch chat.");
        YouTubeChannel = c.Bind("YouTube", "Channel", "",
            "The YouTube channel whose live chat is shown, for example @mychannel. No login is needed. The chat is " +
            "there while the channel is live. Empty: no YouTube chat.");
        KickChannel = c.Bind("Kick", "Channel", "",
            "The name of the Kick channel whose chat is shown, for example mychannel. No login is needed. Empty: no " +
            "Kick chat.");
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no effects)"));
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", debug log " + DebugLog.Value + ")");
        return EnableMod != null && DebugLog != null;
    }

    private static AlertSettings BindAlert(ConfigFile c, string section, string show, string colour, string what)
    {
        var alert = new AlertSettings
        {
            Show = c.Bind(section, "Show", true, show),
            Highlight = c.Bind(section, "Highlight", DefaultSupport,
                Range($"How strong the {colour} strip behind these lines is, in percent. 0: no strip.", 0, Opaque)),
            Pin = c.Bind(section, "Pin", true,
                $"A {what} that a busy chat pushes out of the box stays above it for a while, so nobody is missed."),
            PinSeconds = c.Bind(section, "Pin Seconds", DefaultPin,
                Range($"How long after it arrived a {what} stays pinned, in seconds.", ShortestPin, LongestPin))
        };
        ModLog.Verbose($"ModSettings.BindAlert: {section}, show={alert.Show.Value}, pinned for {alert.PinnedFor} s");
        return alert;
    }

    private static void BindChatBox(ConfigFile c)
    {
        const string section = "Chat Box";
        Layout = c.Bind(section, "Layout", ChatLayout.InPlaceOfGameChat,
            "Where the stream chat is shown. In place of game chat: where Valheim's chat is; that one comes back " +
            "while you type or when a player writes. Above game chat: directly above it. Tabs: one box for both " +
            "chats, Tab View says which of them you see.");
        TabView = c.Bind(section, "Tab View", ChatView.AllChats,
            "Only for the layout Tabs: which chats the box shows. Opening the game's chat always opens the game chat.");
        FadeOut = c.Bind(section, "Fade Out", FadeDelay.AlwaysVisible,
            "How long the stream chat stays on the screen after the newest message.");
        TextSize = c.Bind(section, "Text Size", DefaultTextSize,
            Range("The size of the text.", LeastTextSize, MostTextSize));
        Width = c.Bind(section, "Width", BoxWishes.SameSize,
            Range("The width of the box in percent of Valheim's chat.", LeastPercent, MostPercent));
        Height = c.Bind(section, "Height", BoxWishes.SameSize,
            Range("The height of the box in percent of Valheim's chat.", LeastPercent, MostPercent));
        Rows = c.Bind(section, "Rows", 0,
            Range("How many rows of text the box shows. 0: Height decides. Not used in the layout Tabs, where both " +
                  "chats share the box.", 0, MostRows));
        MoveRight = c.Bind(section, "Move Right", 0,
            Range("Moves the box to the right, negative numbers to the left. It never leaves the screen.", -MostAcross,
                MostAcross));
        MoveUp = c.Bind(section, "Move Up", 0,
            Range("Moves the box up, negative numbers down. It never leaves the screen.", -MostUp, MostUp));
        Background = c.Bind(section, "Background", DefaultBackground,
            Range("How strong the grey behind the text is, in percent. 0: no background.", 0, Opaque));
        NameBackground = c.Bind(section, "Name Background", DefaultNameBackground,
            Range("How strong the dark plate behind a name is, in percent. 0: no plate.", 0, Opaque));
        MentionHighlight = c.Bind(section, "Mention Highlight", DefaultHighlight,
            Range("How strong the golden strip is behind a message that tags the streamer (@name) or answers the " +
                  "streamer, in percent. 0: such a message looks like every other.", 0, Opaque));
        HideBots = c.Bind(section, "Hide Bots", true,
            "Leaves out the messages of chat bots, such as Nightbot and StreamElements.");
        HiddenNames = c.Bind(section, "Hidden Names", "",
            "More names whose messages are not shown, separated by commas, for example your own bot.");
        Icons = c.Bind(section, "Icons", true,
            "Shows before every name which platform it is, a green sword for a moderator of the channel, a golden " +
            "star for a subscriber or member, a heart for a gift or donation, and arrows for a raid.");
        MostMessages = c.Bind(section, "Messages", ChatLog.DefaultCapacity,
            Range("How many messages the box keeps.", LeastMessages, MostKept));
        ModLog.Verbose($"ModSettings.BindChatBox: layout={Layout.Value}, view={TabView.Value}, fade={FadeOut.Value}, " +
                       $"textSize={TextSize.Value}");
    }

    private static ConfigDescription Range(string entry, int least, int most)
    {
        ModLog.Verbose($"ModSettings.Range: {least} to {most} - {entry}");
        return new ConfigDescription(entry, new AcceptableValueRange<int>(least, most));
    }
}
