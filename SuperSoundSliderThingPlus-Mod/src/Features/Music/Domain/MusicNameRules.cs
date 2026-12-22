// MusicNameRules.cs - Pure choice of the track that plays all the time (1.1.0): the player writes a name ...

using System;
using System.Collections.Generic;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Music.Domain;

/// <summary>
///     Pure choice of the track that plays all the time (1.1.0). The player writes a name in the setting: the exact
///     name of a game track (as the log lists them), or just a word of it ("meadows", "crypt", "trader"). The track
///     list comes from the game while it runs; this class only compares texts, so it needs no Unity / Valheim types
///     and no ModLog (guard test): every branch is unit-tested.
/// </summary>
internal static class MusicNameRules
{
    private const double Number2 = 2d;

    /// <summary>The game names its boss tracks "boss_..."; they are never picked by a word, only by their full name.</summary>
    internal const string BossPrefix = "boss";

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
    ///     Expected outcome: the game's track name to play for what the player wrote, or null (nothing written, the list
    ///     is empty or no track fits). Order: the exact name (case does not matter), the same name without spaces and
    ///     dashes, then the shortest track whose name holds what was written (a tie goes to the name that sorts first).
    ///     A boss track is only taken by its full name.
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

    /// <summary>The game's own tracks that are not point of interest music (start, respawn, fight, home).</summary>
    internal static readonly string[] NotPoi = { "intro", "respawn", "combat", "home", "menu" };

    /// <summary>
    ///     Expected outcome: the tracks that fit "point of interest music" (the places, sailing, dungeons, fortresses,
    ///     traders): every track of the game except boss tracks, the fixed tracks in <see cref="NotPoi" /> and the
    ///     biome / time of day tracks the weather plays (<paramref name="environment" />). Sorted, no doubles.
    /// </summary>
    internal static List<string> PoiOnly(IEnumerable<string> all, ICollection<string> environment)
    {
        var poi = new List<string>();
        if (all != null)
        {
            foreach (string name in all)
            {
                bool other = string.IsNullOrEmpty(name) || IsBoss(name) || Array.IndexOf(NotPoi, name) >= 0 ||
                             (environment != null && environment.Contains(name));
                if (!other && !poi.Contains(name))
                {
                    poi.Add(name);
                }
            }

            poi.Sort(StringComparer.Ordinal);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicNameRules.PoiOnly", Number2, $"MusicNameRules.PoiOnly: returns {poi.Count} name(s)");
        }

        return poi;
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
