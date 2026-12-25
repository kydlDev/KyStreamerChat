// ChoiceTexts.cs - the words the F6 page shows for the values of a drop-down.

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Bootstrap;
using KyStreamerChat.Core;

namespace KyStreamerChat.Configuration;

/// <summary>
///     The words the F6 page shows for the values of a drop-down (user, 2026-12-24): "In place of game chat", never
///     InPlaceOfGameChat. KydlCore's text table gets them, so a player can translate them; the settings file keeps the
///     short names. Every drop-down of the mod is covered, also one that is added later.
/// </summary>
internal static class ChoiceTexts
{
    /// Call after KyConfigText.Register: a key that is registered again takes the newer text. Returns how many.
    internal static int Register(ConfigFile file)
    {
        string name = Plugin.ModName;
        string mod = KyConfigTextRules.Slug(name);
        var texts = new Dictionary<string, string>();
        foreach (ConfigDefinition setting in file.Keys.Where(k => file[k].SettingType.IsEnum))
        {
            foreach (string value in Enum.GetNames(file[setting].SettingType))
            {
                texts[KyConfigTextRules.ValueKey(mod, setting.Section, setting.Key, value)] = SpacedWords.Of(value);
            }
        }

        Loc.Register(texts);
        ModLog.Verbose($"ChoiceTexts.Register: returns {texts.Count} for {mod}");
        return texts.Count;
    }
}
