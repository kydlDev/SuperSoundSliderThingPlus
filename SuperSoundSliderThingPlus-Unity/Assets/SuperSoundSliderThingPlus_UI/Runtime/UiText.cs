// UiText.cs - Player-facing text of the mod, English only (user rule: no other languages). Shared by ...

using System.Collections.Generic;

namespace SuperSoundSliderThingPlus.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with
///     "supersoundsliderthingplus_" so it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "supersoundsliderthingplus_menu_title", "SuperSoundSliderThingPlus" },
        { "supersoundsliderthingplus_menu_footer", "Esc to close" },
        { "supersoundsliderthingplus_tab_settings", "Settings" }
    };

    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
