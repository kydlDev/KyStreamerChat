# KyStreamerChat

Shows a streamer's Twitch, YouTube and Kick chat in a transparent, click-through chat box in the game, with BTTV, 7TV and FFZ emotes.

**In development: not released yet.**

## Features
Planned:
- Twitch, YouTube and Kick chat of a streamer in one chat box in the game
- BTTV, 7TV and FFZ emotes
- Transparent, and clicks always go to the game, never to the chat box
- Position and size are set in the F6 menu

## How to use
- Requires **KydlCore** (installed automatically by the mod manager).
- Build pieces of this mod are in the hammer's **KY-Items** category.

## Configuration
`BepInEx/config/com.kydldev.KyStreamerChat.cfg` (or the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |
| General | Enable <Category> (one per functionality) | true | Switches that one functionality on / off (only when the mod has several; delete this row otherwise) |

Edits to the file are picked up while the game runs.

## Multiplayer
Every player needs the mod, in the same version.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev

## License

MIT, see [LICENSE](LICENSE). You are free to use and modify this mod. If you redistribute it or a modified version, keep the copyright notice and credit **kydl-dev** as the original author.
