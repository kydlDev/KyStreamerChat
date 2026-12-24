# KyStreamerChat

Shows a streamer's Twitch, YouTube and Kick chat in a transparent, click-through chat box in the game, with BTTV, 7TV and FFZ emotes.

**In development: not released yet.**

## Features
Working now:
- The Twitch chat of a channel in a box in the game. Type the channel name, no login needed
- A light grey behind the text, as strong as you like, and it never takes a click: clicks always go to the game
- Three layouts: in place of Valheim's chat, above it, or one box for both chats
- Always visible, or faded out 15, 30, 45 or 60 seconds after the newest message
- Messages a moderator deletes disappear from the box too

Planned:
- YouTube and Kick chat
- BTTV, 7TV and FFZ emotes, still and animated

## How to use
1. Install the mod. **KydlCore** is required; the mod manager installs it for you.
2. Press **F6** in the game and open KyStreamerChat.
3. Type the channel name in the Twitch settings.

## Configuration
`BepInEx/config/com.kydldev.KyStreamerChat.cfg` (or the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| General | Enable Twitch | true | Shows the Twitch chat of the channel below |
| Chat Box | Layout | In place of game chat | In place of game chat, Above game chat or Tabs (one box for both chats) |
| Chat Box | Tab View | All chats | Only for Tabs: All chats, Game chat only or Streamer chat only |
| Chat Box | Fade Out | Always visible | How long the chat stays after the newest message |
| Chat Box | Text Size | 18 | Size of the text (10 to 48) |
| Chat Box | Width, Height | 100 | Size of the box in percent of Valheim's chat (30 to 400) |
| Chat Box | Move Right, Move Up | 0 | Moves the box; negative numbers go left and down |
| Chat Box | Background | 40 | How strong the grey behind the text is, in percent; 0 is none |
| Chat Box | Messages | 50 | How many messages the box keeps (5 to 200) |
| Twitch | Channel | empty | The channel name, for example mychannel |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |

Edits to the file are picked up while the game runs.

## Multiplayer
Only you need the mod. Other players and the server do not need it, and they do not see your chat box.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev

## License

MIT, see [LICENSE](LICENSE). You are free to use and modify this mod. If you redistribute it or a modified version, keep the copyright notice and credit **kydl-dev** as the original author.
