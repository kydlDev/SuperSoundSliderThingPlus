// MusicSettings.cs - The settings of the music extras (1.1.0): a track that plays all the time, a fade between ...

using BepInEx.Configuration;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Configuration;

/// <summary>
///     The settings of the music extras (1.1.0): a track that plays all the time, a fade between two overlapping point
///     of interest tracks, and the player's own music file. Bound from ModSettings.Bind (the switch in [General], the
///     rest in [Music], in the order the F6 tab shows them). Every value is read at call time, so a change applies at
///     once.
/// </summary>
internal static class MusicSettings
{
    private const double Number2 = 2d;

    private static ConfigEntry<bool> _enable;
    private static ConfigEntry<string> _always;
    private static ConfigEntry<bool> _bossOver;
    private static ConfigEntry<bool> _eventOver;
    private static ConfigEntry<int> _fade;
    private static ConfigEntry<string> _file;
    private static ConfigEntry<bool> _equalize;

    /// <summary>Do the music extras work? Enable Mod AND [General] Enable Music Extras; read at call time.</summary>
    internal static bool On
    {
        get
        {
            bool on = ModSettings.On && (_enable == null || _enable.Value);
            if (RuleLog.IsOn())
            {
                ModLog.Every("MusicSettings.On", Number2, $"MusicSettings.On: returns {on}");
            }

            return on;
        }
    }

    /// <summary>What the player wrote for the track that plays all the time ("" = none).</summary>
    internal static string AlwaysWritten => _always == null ? string.Empty : _always.Value ?? string.Empty;

    /// <summary>May boss music play over the always-play track? (off by default)</summary>
    internal static bool BossOver => _bossOver != null && _bossOver.Value;

    /// <summary>May event music play over the always-play track? (off by default)</summary>
    internal static bool EventOver => _eventOver != null && _eventOver.Value;

    /// <summary>The fade between overlapping POI tracks in whole seconds, 0..6 (0 = the game's own change).</summary>
    internal static int FadeSeconds => _fade == null ? 0 : MusicFadeRules.ClampSeconds(_fade.Value);

    /// <summary>What the player wrote for the music file ("" = none).</summary>
    internal static string FileWritten => _file == null ? string.Empty : _file.Value ?? string.Empty;

    /// <summary>Is the music file matched to the loudness of the game sounds?</summary>
    internal static bool EqualizeFile => _equalize == null || _equalize.Value;

    /// <summary>Binds the switch in [General]. Expected outcome: the entry.</summary>
    internal static ConfigEntry<bool> BindGeneral(ConfigFile c)
    {
        _enable = c.Bind("General", "Enable Music Extras", true,
            "The settings of [Music] that add to the game's music work: a track that plays all the time, the fade " +
            "between two points of interest, and your own music file. Off = the game's music is left alone.");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicSettings.BindGeneral(c={c}): returns {_enable}");
        }

        return _enable;
    }

    private static string[] Choices()
    {
        var all = new string[MusicNameRules.Choices.Length + 1];
        all[0] = string.Empty;
        MusicNameRules.Choices.CopyTo(all, 1);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicSettings.Choices: returns {all.Length} value(s)");
        }

        return all;
    }
    /// <summary>Binds the music extras in [Music]. Expected outcome: true when every entry is bound.</summary>
    internal static bool BindMusic(ConfigFile c, string section)
    {
        _always = c.Bind(section, "Always Play Music", string.Empty, new ConfigDescription(
            "A music track that plays all the time, whatever place you are in. Pick from the list: the music of a " +
            "biome (meadows, blackforest, swamp, mountain, plains, mistlands, ashlands, deepnorth), sailing and " +
            "sailing_ashlands (the sea), or a place (home, location_forest = Black Forest village, " +
            "location_haldor = trader Haldor, forestcrypt = Black Forest crypts, frostcaves, plainstower, " +
            "location_dvergrtower, location_dvergrexc, location_ashlands_ruins = Ashlands ruins and fortresses, " +
            "location_deepnorth_*, deepnorth_*, forestcrypthildir, frostcaveshildir = Hildir's places). Boss and " +
            "event music do not play over it unless you tick the two boxes below. Empty = the game chooses.",
            new AcceptableValueList<string>(Choices())));        _bossOver = c.Bind(section, "Boss Music Plays Over Always Music", false,
            "Boss music plays over the track above (and the track comes back when the boss music ends). Off = the " +
            "track above keeps playing during boss fights.");
        _eventOver = c.Bind(section, "Event Music Plays Over Always Music", false,
            "Event music (raids and other random events) plays over the track above. Off = the track above keeps " +
            "playing during events.");
        _fade = c.Bind(section, "POI music fade seconds", 0, new ConfigDescription(
            "How long the music takes to change from one point of interest to the next (when [Music] POI music " +
            "overlap picks the nearer one): the old track gets quieter while the new one gets louder up to its " +
            "volume. 0 = the game's own change, 1 to 6 seconds in steps of 1.",
            new AcceptableValueRange<int>(MusicFadeRules.MinSeconds, MusicFadeRules.MaxSeconds)));
        _file = c.Bind(section, "External Music File", string.Empty,
            "Your own music file to play instead of the game's music (.wav, .ogg or .mp3). Write the whole path, " +
            "for example D:\\Music\\song.mp3, or just a file name: then it is looked for in " +
            "BepInEx\\config\\SuperSoundSliderThingPlus\\Music. It plays on repeat; the game's music is silent while " +
            "it plays. Empty = the game's music.");
        _equalize = c.Bind(section, "External Music Equalize", true,
            "Match the loudness of your music file to the other game sounds (like [General] EqualizeLoudness does " +
            "for the game's own sounds), so a loud song does not drown them. Off = the file plays as it is.");
        bool bound = _always != null && _bossOver != null && _eventOver != null && _fade != null &&
                     _file != null && _equalize != null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicSettings.BindMusic(c={c}, section={section}): returns {bound}");
        }

        return bound;
    }
}
