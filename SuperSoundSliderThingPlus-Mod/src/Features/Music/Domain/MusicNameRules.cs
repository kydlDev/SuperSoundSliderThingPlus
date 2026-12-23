// MusicNameRules.cs - Pure choice of the track that plays all the time (1.0.4): the player writes a name ...

using System;
using System.Collections.Generic;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Music.Domain;

/// <summary>
///     Pure choice of the track that plays all the time (1.0.4). The settings page offers friendly names (Entries);
///     this class turns the picked name into the game's track name and looks it up in the game's own list. It only
///     compares texts, so it needs no Unity / Valheim types and no ModLog (guard test): every branch is unit-tested.
/// </summary>
internal static class MusicNameRules
{
    private const double LogSeconds = 2d;

    /// <summary>
    ///     The tracks the player can pick for "plays all the time", with the name the settings page shows (this is the
    ///     value in the config file and the text in English.json that players can translate), from the game's own track
    ///     list (read from the game's files 2026-12-22): the music of the biomes, sailing (sea) and the points of
    ///     interest. Boss, fight, event, start, respawn, menu, credits and the morning / evening tracks are not
    ///     offered.
    /// </summary>
    internal static readonly string[][] Entries =
    {
        new[] { "Meadows", "meadows" }, new[] { "Black Forest", "blackforest" }, new[] { "Swamp", "swamp" },
        new[] { "Mountain", "mountain" }, new[] { "Plains", "plains" }, new[] { "Mistlands", "mistlands" },
        new[] { "Ashlands", "ashlands" }, new[] { "Deep North", "deepnorth" },
        new[] { "Sailing", "sailing" }, new[] { "Sailing (Ashlands)", "sailing_ashlands" },
        new[] { "Home", "home" }, new[] { "Black Forest camps", "location_forest" },
        new[] { "Trader Haldor", "location_haldor" }, new[] { "Black Forest crypts", "forestcrypt" },
        new[] { "Black Forest crypts (Hildir)", "forestcrypthildir" }, new[] { "Frost caves", "frostcaves" },
        new[] { "Frost caves (Hildir)", "frostcaveshildir" }, new[] { "Plains tower", "plainstower" },
        new[] { "Mistlands Dvergr tower", "location_dvergrtower" },
        new[] { "Mistlands Dvergr excavation", "location_dvergrexc" },
        new[] { "Ashlands ruins and fortresses", "location_ashlands_ruins" },
        new[] { "Deep North memorial site", "location_deepnorth_memorialsite" },
        new[] { "Deep North timber hall village", "location_deepnorth_timberhallvillage" },
        new[] { "Deep North Morkhalla", "deepnorth_morkhalla" },
        new[] { "Deep North winding tunnels", "deepnorth_windingtunnels" }
    };

    /// <summary>Expected outcome: the names the settings page shows, in order.</summary>
    internal static string[] Labels()
    {
        string[] labels = new string[Entries.Length];
        for (int i = 0; i < Entries.Length; i++)
        {
            labels[i] = Entries[i][0];
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.Labels", LogSeconds, $"MusicNameRules.Labels: returns {labels.Length} " +
                                                               $"name(s)");
        }

        return labels;
    }

    /// <summary>
    ///     Expected outcome: the game's track name the settings page name stands for (case does not matter), or null
    ///     for an empty or unknown name.
    /// </summary>
    internal static string TrackFor(string label)
    {
        string track = null;
        string wanted = label?.Trim();
        foreach (string[] entry in Entries)
        {
            if (string.Equals(entry[0], wanted, StringComparison.OrdinalIgnoreCase))
            {
                track = entry[1];
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.TrackFor", LogSeconds,
                $"MusicNameRules.TrackFor(label={label}): returns {track}");
        }

        return track;
    }

    /// <summary>
    ///     Expected outcome: the track of the game's list that is called <paramref name="track" /> (the game's own
    ///     spelling), or null when the game has no such track.
    /// </summary>
    internal static string InGame(string track, IEnumerable<string> all)
    {
        string found = null;
        if (!string.IsNullOrEmpty(track) && all != null)
        {
            foreach (string name in all)
            {
                if (string.Equals(name, track, StringComparison.OrdinalIgnoreCase))
                {
                    found = name;
                }
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.InGame", LogSeconds, $"MusicNameRules.InGame(track={track}): returns " +
                                                               $"{found}");
        }

        return found;
    }
}
