# KyStreamerChat

Shows a streamer's Twitch, YouTube and Kick chat in a transparent, click-through chat box in the game, with BTTV, 7TV and FFZ emotes.

**In development: not released yet.**

## Features
- The Twitch, YouTube and Kick chat of a channel together in one box. Type the channel names, no login needed
- BTTV, 7TV and FFZ emotes, still and animated, and the platforms' own emotes. The lists are kept up to date while you play
- Typed smileys such as `<3` and `:)` are shown as pictures on every platform
- An icon before every name shows where the viewer writes, a green sword marks the moderators, and a golden star marks subscribers (members on YouTube)
- Subscriptions, gifted subscriptions and donations (paid messages, bits, Kicks) stand out with a purple strip, so nobody is missed. A gift is one line with the number
- A raid is announced: who is coming, on which platform and with how many viewers
- In a busy chat, gifts, donations and raids stay pinned above the box for a while
- Messages of chat bots such as Nightbot are left out, and you can hide more names
- Long messages are always shown whole
- A message that tags the streamer (`@name`) or answers the streamer gets a golden strip, so it stands out
- A Status page in the F6 menu shows whether every chat is connected, and has a button to load the emotes again
- A light grey behind the text and a dark plate behind every name, both as strong as you like
- The box never takes a click: clicks always go to the game
- Three layouts: in place of Valheim's chat, above it, or one box for both chats
- Always visible, or faded out 15, 30, 45 or 60 seconds after the newest message
- Messages a moderator deletes disappear from the box too

## How to use
1. Install the mod. **KydlCore** is required; the mod manager installs it for you.
2. Press **F6** in the game and open KyStreamerChat.
3. Type the channel name in the Twitch, YouTube or Kick settings, one or all of them.

YouTube has a chat only while the channel is live. The emotes of a channel come from 7TV, BTTV and FFZ for Twitch, from BTTV for YouTube and from 7TV for Kick; the emotes everybody can use work on all three.

## Configuration
`BepInEx/config/com.kydldev.KyStreamerChat.cfg` (or the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| General | Enable Twitch, Enable YouTube, Enable Kick | true | Shows the chat of the channel you typed for that platform |
| General | Enable Emotes | true | Shows the emotes of BTTV, 7TV and FFZ as pictures; off: their words |
| Chat Box | Layout | In place of game chat | In place of game chat, Above game chat or Tabs (one box for both chats) |
| Chat Box | Tab View | All chats | Only for Tabs: All chats, Game chat only or Streamer chat only |
| Chat Box | Fade Out | Always visible | How long the chat stays after the newest message |
| Chat Box | Text Size | 18 | Size of the text (10 to 48) |
| Chat Box | Width, Height | 100 | Size of the box in percent of Valheim's chat (30 to 400) |
| Chat Box | Rows | 0 | How many rows of text the box shows (up to 50); 0 lets Height decide. Not used in the layout Tabs |
| Chat Box | Move Right, Move Up | 0 | Moves the box; negative numbers go left and down |
| Chat Box | Background | 40 | How strong the grey behind the text is, in percent; 0 is none |
| Chat Box | Name Background | 60 | How strong the dark plate behind a name is, in percent; 0 is none |
| Chat Box | Mention Highlight | 45 | How strong the golden strip is behind a message for the streamer, in percent; 0 is none |
| Chat Box | Hide Bots | true | Leaves out the messages of chat bots |
| Chat Box | Hidden Names | empty | More names whose messages are not shown, separated by commas |
| Chat Box | Icons | true | The platform before every name, a green sword for moderators, a golden star for subscribers, a heart for gifts and donations |
| Chat Box | Messages | 50 | How many messages the box keeps (5 to 200) |
| Donations | Show | true | Shows when somebody subscribes, gifts subscriptions or donates |
| Donations | Highlight | 60 | How strong the purple strip behind such a line is, in percent; 0 is none |
| Donations | Pin, Pin Seconds | true, 30 | A gift or donation that a busy chat pushes out of the box stays above it, up to so many seconds after it arrived (5 to 300) |
| Raids | Show | true | Shows who is raiding the channel, on which platform and with how many viewers |
| Raids | Highlight | 60 | How strong the orange strip behind a raid is, in percent; 0 is none |
| Raids | Pin, Pin Seconds | true, 30 | The same as for donations, but for raids |
| Emotes | Animated | true | Off: emotes that move stand still |
| Emotes | Size | 140 | Height of an emote in percent of the text (50 to 300) |
| Twitch, YouTube, Kick | Channel | empty | The channel name, for example mychannel |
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
