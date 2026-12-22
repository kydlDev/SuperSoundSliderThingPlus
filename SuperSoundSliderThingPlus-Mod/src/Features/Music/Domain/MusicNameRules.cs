// MusicNameRules.cs - Pure choice of the track that plays all the time (1.1.0): the player writes a name ...

using System;
using System.Collections.Generic;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Music.Domain;

/// <summary>
///     Pure choice of the track that plays all the time (1.1.0). The player writes a name in the setting: the exact
///     name of a game track (as the log lists them), or just a word of it ("meadows", "crypt", "trader"). The track
///     list comes from the game while it runs; this class only compares texts, so it needs no Unity / Valheim types and
///     no ModLog (guard test): every branch is unit-tested.
/// </summary>
internal static class MusicNameRules
{
    private const double Number2 = 2d;

    /// <summary>
    ///     The game names its boss tracks "boss_..."; they are never picked by a word, only by their full name.
    /// </summary>
    internal const string BossPrefix = "boss";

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

    /// <summary>
    ///     Expected outcome: the text in lower case with only letters and digits ("Black Forest" and "black_forest"
    ///     both give "blackforest"); empty for null.
    /// </summary>
    internal static string Normalize(string text)
    {
        string normalized = string.Empty;
        if (!string.IsNullOrEmpty(text))
        {
            var chars = new List<char>(text.Length);
            foreach (char c in text)
            {
                if (char.IsLetterOrDigit(c))
                {
                    chars.Add(char.ToLowerInvariant(c));
                }
            }

            normalized = new string(chars.ToArray());
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.Normalize", Number2,
                $"MusicNameRules.Normalize(text={text}): returns {normalized}");
        }

        return normalized;
    }

    /// <summary>
    ///     Expected outcome: the game's track name to play for what the player wrote, or null (nothing written, the
    ///     list is empty or no track fits). Order: the exact name (case does not matter), the same name without spaces
    ///     and dashes, then the shortest track whose name holds what was written (a tie goes to the name that sorts
    ///     first). A boss track is only taken by its full name.
    /// </summary>
    internal static string Resolve(string wanted, IReadOnlyList<string> available)
    {
        string key = Normalize(wanted);
        string found = null;
        if (key.Length > 0 && available != null)
        {
            found = FindExact(key, available) ?? FindContaining(key, available);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.Resolve", Number2,
                $"MusicNameRules.Resolve(wanted={wanted}, available={available?.Count ?? 0}): returns {found}");
        }

        return found;
    }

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
            RuleLog.Every("MusicNameRules.Labels", Number2, $"MusicNameRules.Labels: returns {labels.Length} name(s)");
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
        foreach (string[] entry in Entries)
        {
            if (string.Equals(entry[0], label?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                track = entry[1];
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.TrackFor", Number2,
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
            RuleLog.Every("MusicNameRules.InGame", Number2, $"MusicNameRules.InGame(track={track}): returns {found}");
        }

        return found;
    }

    private static string FindExact(string key, IReadOnlyList<string> available)
    {
        string exact = null;
        for (int i = 0; i < available.Count && exact == null; i++)
        {
            if (Normalize(available[i]) == key)
            {
                exact = available[i];
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.FindExact", Number2,
                $"MusicNameRules.FindExact(key={key}): returns {exact}");
        }

        return exact;
    }

    private static string FindContaining(string key, IReadOnlyList<string> available)
    {
        string best = null;
        foreach (string name in available)
        {
            string normalized = Normalize(name);
            bool fits = normalized.IndexOf(key, StringComparison.Ordinal) >= 0 && !IsBoss(normalized);
            if (fits && IsBetter(name, best))
            {
                best = name;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.FindContaining", Number2,
                $"MusicNameRules.FindContaining(key={key}): returns {best}");
        }

        return best;
    }

    private static bool IsBoss(string normalizedName)
    {
        bool boss = normalizedName.StartsWith(BossPrefix, StringComparison.Ordinal);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.IsBoss", Number2,
                $"MusicNameRules.IsBoss(normalizedName={normalizedName}): returns {boss}");
        }

        return boss;
    }

    private static bool IsBetter(string candidate, string current)
    {
        bool better = current == null || candidate.Length < current.Length ||
                      (candidate.Length == current.Length &&
                       string.CompareOrdinal(candidate, current) < 0);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.IsBetter", Number2,
                $"MusicNameRules.IsBetter(candidate={candidate}, current={current}): returns {better}");
        }

        return better;
    }
}
