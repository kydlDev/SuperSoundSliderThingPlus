// CustomSoundRules.cs - Pure rules of the player's own sound sliders (1.0.3): the names the player writes in ...

using System;
using System.Collections.Generic;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Pure rules of the player's own sound sliders (1.0.3): the names the player writes in one text box
///     ("sfx_wolf_howl, sfx_fire"), which names are usable, and which name a sound matches. A name matches every sound
///     whose name CONTAINS it (case does not matter; spaces count as underscores, so "wolf howl" finds sfx_wolf_haul
///     only by its real name - the English name is for reading); with several matches the longest name wins.
/// </summary>
internal static class CustomSoundRules
{
    private const double LogSeconds = 2d;

    internal const int MaxNames = 40;
    internal const int MinLength = 2;
    internal const int MaxLength = 64;

    /// <summary>
    ///     The key of the text box itself; a sound named like this cannot get a slider (it would collide in the config
    ///     file).
    /// </summary>
    internal const string ListKey = "Sound names";

    private static readonly char[] Separators = { ',', ';' };
    private static readonly char[] Forbidden = { '=', '\n', '\r', '\t', '\\', '"', '\'', '[', ']' };

    /// <summary>Expected outcome: the name without "(Clone)", trimmed, lower case; empty for null.</summary>
    internal static string Normalise(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundRules.Normalise(name={name})");
        }

        return string.IsNullOrEmpty(name)
            ? string.Empty
            : name.Replace("(Clone)", string.Empty).Replace("(clone)", string.Empty).Trim().ToLowerInvariant();
    }

    /// <summary>
    ///     Expected outcome: true when the (normalised) name can be a slider name: 2-64 characters, none of = [ ]
    ///     quotes backslash or control characters, not the text box's own key.
    /// </summary>
    internal static bool IsValid(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundRules.IsValid(name={name})");
        }

        if (name == null || name.Length < MinLength || name.Length > MaxLength)
        {
            const bool badLength = false;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"CustomSoundRules.IsValid: returns {badLength} (name missing or length out of range)");
            }

            return badLength;
        }

        if (name.IndexOfAny(Forbidden) >= 0)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.IsValid:31", LogSeconds,
                    $"CustomSoundRules.IsValid: returns false (line 31) - inputs (name={name})");
            }

            return false;
        }

        {
            bool isValid = !string.Equals(name, ListKey, StringComparison.OrdinalIgnoreCase);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.IsValid:32", LogSeconds,
                    $"CustomSoundRules.IsValid: returns {isValid} (line 32)");
            }

            return isValid;
        }
    }

    /// <summary>
    ///     Expected outcome: the usable names of the text, normalised, without duplicates, in the order written, at
    ///     most <see cref="MaxNames" />.
    /// </summary>
    internal static List<string> ParseList(string text)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundRules.ParseList(text={text})");
        }

        var names = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
        {
            List<string> parseList = names;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.ParseList:40", LogSeconds,
                    $"CustomSoundRules.ParseList: returns {parseList} (line 40)");
            }

            return parseList;
        }

        foreach (string part in text.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            string name = Normalise(part);
            if (IsValid(name) && !names.Contains(name) && names.Count < MaxNames)
            {
                names.Add(name);
            }
        }

        {
            List<string> parseListResult = names;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.ParseList:46", LogSeconds,
                    $"CustomSoundRules.ParseList: returns {parseListResult} (line 46)");
            }

            return parseListResult;
        }
    }

    /// <summary>
    ///     Expected outcome: the text with the name added (written the way the list is written: "a, b"); unchanged for
    ///     an unusable or known name.
    /// </summary>
    internal static string AddName(string text, string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundRules.AddName(text={text}, name={name})");
        }

        string wanted = Normalise(name);
        List<string> names = ParseList(text);
        if (!IsValid(wanted) || names.Contains(wanted) || names.Count >= MaxNames)
        {
            string addName = text ?? string.Empty;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.AddName:55", LogSeconds,
                    $"CustomSoundRules.AddName: returns {addName} (line 55)");
            }

            return addName;
        }

        names.Add(wanted);
        {
            string join = string.Join(", ", names.ToArray());
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.AddName:57", LogSeconds,
                    $"CustomSoundRules.AddName: returns {join} (line 57)");
            }

            return join;
        }
    }

    /// <summary>
    ///     Expected outcome: the text without the name (rewritten as "a, b"); unchanged when the name is not in it.
    /// </summary>
    internal static string RemoveName(string text, string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundRules.RemoveName(text={text}, name={name})");
        }

        string wanted = Normalise(name);
        List<string> names = ParseList(text);
        if (!names.Remove(wanted))
        {
            string removeName = text ?? string.Empty;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.RemoveName:66", LogSeconds,
                    $"CustomSoundRules.RemoveName: returns {removeName} (line 66)");
            }

            return removeName;
        }

        {
            string removeNameResult = string.Join(", ", names.ToArray());
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.RemoveName:67", LogSeconds,
                    $"CustomSoundRules.RemoveName: returns {removeNameResult} (line 67)");
            }

            return removeNameResult;
        }
    }

    /// <summary>
    ///     Does the sound's name hold the written name, as written or with "_" for its blanks? The second text is built
    ///     only when there is a blank. Expected outcome: true when one of both is found.
    /// </summary>
    private static bool Holds(string sound, string name)
    {
        bool holds = sound.Contains(name) || (name.IndexOf(' ') >= 0 && sound.Contains(name.Replace(' ', '_')));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CustomSoundRules.Holds", LogSeconds,
                $"CustomSoundRules.Holds(sound={sound}, name={name}): returns {holds}");
        }

        return holds;
    }

    /// <summary>
    ///     Expected outcome: the index of the longest name that the (normalised) sound name contains; -1 when none
    ///     matches.
    /// </summary>
    internal static int BestMatch(IList<string> names, string sound)
    {
        int best = -1;
        bool usable = names != null && !string.IsNullOrEmpty(sound);
        int count = usable ? names.Count : 0;
        for (int i = 0; i < count; i++)
        {
            string n = names[i];
            bool longer = !string.IsNullOrEmpty(n) && (best < 0 || n.Length > names[best].Length);
            if (longer && Holds(sound, n))
            {
                best = i;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("CustomSoundRules.BestMatch", LogSeconds,
                $"CustomSoundRules.BestMatch({count} name(s), sound={sound}): returns {best}");
        }

        return best;
    }

    /// <summary>
    ///     Expected outcome: the loudness factor 0..1 of a mute level in percent (0 = full loudness); 1 when the level
    ///     is not a number.
    /// </summary>
    internal static float Factor(float mute)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CustomSoundRules.Factor", LogSeconds, $"CustomSoundRules.Factor(mute={mute})");
        }

        OperationResponse<float> r = SoundMixRules.Factor(SoundMixRules.MinMute, mute);
        {
            float factorResult = r.IsSuccess ? r.Value : 1f;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CustomSoundRules.Factor:89", LogSeconds,
                    $"CustomSoundRules.Factor: returns {factorResult} (line 89)");
            }

            return factorResult;
        }
    }
}
