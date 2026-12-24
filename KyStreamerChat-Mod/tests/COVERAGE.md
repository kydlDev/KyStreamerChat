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
| Chat box: messages, moderator deletes, clean text, name colours | ChatLogTests, ChatTextTests | - | twitch-lines | - | Unit automated; TestLab not run yet |
| Chat box: three layouts, fading, place on the screen | ChatRulesTests | - | layouts | look of the box (user) | Unit automated; TestLab not run yet |
| Chat box never takes a click | - | - | twitch-lines | click through it in game | TestLab not run yet |
| Twitch: lines, channel name, retry wait | TwitchTests, CoreTests | - | twitch-lines | a real channel | Unit automated; TestLab not run yet |
| Twitch: real connection in the game (TLS in the game's runtime) | - | - | - | - | Gap |
| Persistence (relog) | | | | | Gap |
| Multiplayer (virtual player `peerJoin`) | | | | real 2-player smoke test | Gap |
| KY-Items contributions | | | | | Gap |
