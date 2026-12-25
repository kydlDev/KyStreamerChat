# KyStreamerChat - test coverage (spec 12)

Every requirement, and where it is tested. **Automated** = covered by an automated test that ran green; **Manual** = needs a person
(`KyStreamerChat-Manual` suite or the release checklist); **Gap** = not covered yet. Never mark an untested behaviour as covered.
Update this file with every feature and every new test.

| Feature / requirement | Unit | Integration | TestLab | Manual | Status |
|---|---|---|---|---|---|
| Loads with its exact KydlCore, no errors | - | ManifestTests, ArchitectureRulesTests | startup-clean | - | Automated |
| KY hub page (F6): registered, tabs, opens / closes | - | - | hub-page | hub-look (theme, real keys) | Automated + Manual |
| Feature switches live (Enable Mod / Enable), no stale tabs | KydlCore.Core FeatureRegistry | - | feature-toggle | - | Automated |
| Player config layout (Enable Mod, DebugLog, ranges) | - | SettingsTests | (configOverrides) | - | Automated |
| Harmony patch targets still exist in the game | - | PatchTargetsTests | - | - | Automated |
| Chat box: messages, moderator deletes, clean text, name colours | ChatLogTests, ChatTextTests | - | twitch-lines | - | Automated |
| Chat box: three layouts, fading, place on the screen | ChatRulesTests | - | layouts, visual-box | look of the box (user) | Automated + Manual |
| Chat box never takes a click | - | - | twitch-lines, visual-box | click through it in game | Automated + Manual |
| Twitch: lines, channel name, retry wait | TwitchTests, CoreTests | - | twitch-lines | a real channel | Automated |
| Twitch: real connection in the game (TLS in the game's runtime) | - | - | twitch-live | - | Automated |
| Kick and YouTube: channel names, messages, deletes, moderators | KickTests, YouTubeTests | - | visual-box | a real channel | Automated |
| Kick and YouTube: real connections in the game | - | - | platforms-live | - | Automated |
| Emotes: lists, order, changes while playing, GIF | EmoteTests, EmoteAddressTests, EmoteTextTests, JsonReaderTests, GifReaderTests | - | twitch-live | look of the emotes (user) | Automated + Manual |
| Emotes: the news line of 7TV opens in the game | EmoteTests | - | platforms-live | - | Automated |
| Emotes: the lists of BTTV and FFZ are read every minute | EmoteTests, EmoteAddressTests | - | emote-update | - | Automated |
| Emotes: a real change by a streamer arrives while playing | - | - | - | add an emote on 7TV while playing | Gap |
| Icons, moderator badge, plates behind the names | EmoteAddressTests, ChatLogTests | - | visual-box | look (user) | Automated + Manual |
| Subscriber icon, messages for the streamer | TwitchTests, KickTests, YouTubeTests, MentionsTests, ChatLogTests | - | visual-box | look (user) | Automated |
| Subscriptions, gifts, donations; one line for a gift | TwitchTests, KickTests, YouTubeTests, ChatLogTests, MentionsTests | - | visual-support | look (user) | Automated |
| Bots and names the player typed are hidden | PinTests, TwitchTests, KickTests | - | visual-support | - | Automated |
| Gifts and donations stay pinned | PinTests | - | visual-support | look (user) | Automated |
| A long message is shown whole | ChatRulesTests (place) | - | visual-support | look (user) | Automated |
| Characters the game's font cannot draw are left out | WritableTextTests | - | twitch-lines | - | Automated |
| Emoji of Twitch and Kick are the pictures of YouTube | EmojiTests | - | twitch-lines | - | Automated |
| What the mod costs per frame | - | - | bench | - | Automated |
| Raids: who, platform, viewers | TwitchTests, KickTests, YouTubeTests, MentionsTests | - | visual-support | look (user) | Automated |
| Number of rows | ChatRulesTests (place) | - | visual-support | look (user) | Automated |
| Status page: what every chat does, Reload emotes | MentionsTests | - | hub-page, feature-toggle, platforms-live | press the button | Automated |
| Anything a viewer or a service sends is safe | ChatPropertyTests (FsCheck) | - | - | - | Automated |
| A connection that Twitch ends comes back by itself | CoreTests (waiting times) | - | twitch-live | - | Automated |
| The network goes away and comes back | CoreTests (waiting times) | - | - | switch the network off and on | Gap |
| Persistence (relog) | | | | | Gap |
| Multiplayer (virtual player `peerJoin`) | | | | real 2-player smoke test | Gap |
| KY-Items contributions | | | | | Gap |
