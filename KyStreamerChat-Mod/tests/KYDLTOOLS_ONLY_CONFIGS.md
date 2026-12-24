# KydlTools-only configs (user rule, 2026-12-22)

Settings that exist only for the developer to tune in KydlTools (hand offsets, dev tunables, debug values) are not for players.
This holds for EVERY mod:

- They are hidden from the player: `Browsable = false` / not shown on the F6 hub page, and not in the end-user config UI.
- They are NOT translated: no Loc keys, no entry in `English.json`, no config-text text. Nothing to localise for them.
- The config-text check (G26) must not demand text for them. Excuse them in `_agent\lab\config-text-excused.json`:
  `[ { "section": "<section>", "key": "<key>", "reason": "user 2026-12-22: KydlTools-only dev config, hidden, untranslated" } ]`
  (key `"*"` = the whole section). This is the rule, not a per-mod favour: the excuse needs no further OK from the user.
- A setting the player can see and change is never excused; it gets its text and translation as usual.
