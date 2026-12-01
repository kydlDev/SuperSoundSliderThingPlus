using System;
using System.Collections.Generic;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
/// Pure rules of the player's own sound sliders (1.0.3): the names the player writes in one text box ("sfx_wolf_howl, sfx_fire"), which names are usable,
/// and which name a sound matches. A name matches every sound whose name CONTAINS it (case does not matter; spaces count as underscores, so "wolf howl" finds sfx_wolf_haul only by its real name - the English name is for reading); with several matches the longest name wins.
/// </summary>
internal static class CustomSoundRules
{
    internal const int MaxNames = 40, MinLength = 2, MaxLength = 64;
    /// <summary>The key of the text box itself; a sound named like this cannot get a slider (it would collide in the config file).</summary>
    internal const string ListKey = "Sound names";
    private static readonly char[] Separators = { ',', ';' };
    private static readonly char[] Forbidden = { '=', '\n', '\r', '\t', '\\', '"', '\'', '[', ']' };

    /// <summary>Expected outcome: the name without "(Clone)", trimmed, lower case; empty for null.</summary>
    internal static string Normalise(string name)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"CustomSoundRules.Normalise(name={name})");
        return string.IsNullOrEmpty(name) ? string.Empty : name.Replace("(Clone)", string.Empty).Replace("(clone)", string.Empty).Trim().ToLowerInvariant();
    }

    /// <summary>Expected outcome: true when the (normalised) name can be a slider name: 2-64 characters, none of = [ ] quotes backslash or control characters, not the text box's own key.</summary>
    internal static bool IsValid(string name)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"CustomSoundRules.IsValid(name={name})");
        if (name == null || name.Length < MinLength || name.Length > MaxLength) return false;
        if (name.IndexOfAny(Forbidden) >= 0) { if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.IsValid:31", 2d, $"CustomSoundRules.IsValid: returns false (line 31) - inputs (name={name})"); return false; }
        { var returnedAt32 = !string.Equals(name, ListKey, StringComparison.OrdinalIgnoreCase); if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.IsValid:32", 2d, $"CustomSoundRules.IsValid: returns {returnedAt32} (line 32)"); return returnedAt32; }
    }

    /// <summary>Expected outcome: the usable names of the text, normalised, without duplicates, in the order written, at most <see cref="MaxNames"/>.</summary>
    internal static List<string> ParseList(string text)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"CustomSoundRules.ParseList(text={text})");
        var names = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) { var returnedAt40 = names; if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.ParseList:40", 2d, $"CustomSoundRules.ParseList: returns {returnedAt40} (line 40)"); return returnedAt40; }
        foreach (string part in text.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            string name = Normalise(part);
            if (IsValid(name) && !names.Contains(name) && names.Count < MaxNames) names.Add(name);
        }
        { var returnedAt46 = names; if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.ParseList:46", 2d, $"CustomSoundRules.ParseList: returns {returnedAt46} (line 46)"); return returnedAt46; }
    }

    /// <summary>Expected outcome: the text with the name added (written the way the list is written: "a, b"); unchanged for an unusable or known name.</summary>
    internal static string AddName(string text, string name)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"CustomSoundRules.AddName(text={text}, name={name})");
        string wanted = Normalise(name);
        List<string> names = ParseList(text);
        if (!IsValid(wanted) || names.Contains(wanted) || names.Count >= MaxNames) { var returnedAt55 = text ?? string.Empty; if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.AddName:55", 2d, $"CustomSoundRules.AddName: returns {returnedAt55} (line 55)"); return returnedAt55; }
        names.Add(wanted);
        { var returnedAt57 = string.Join(", ", names.ToArray()); if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.AddName:57", 2d, $"CustomSoundRules.AddName: returns {returnedAt57} (line 57)"); return returnedAt57; }
    }

    /// <summary>Expected outcome: the text without the name (rewritten as "a, b"); unchanged when the name is not in it.</summary>
    internal static string RemoveName(string text, string name)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"CustomSoundRules.RemoveName(text={text}, name={name})");
        string wanted = Normalise(name);
        List<string> names = ParseList(text);
        if (!names.Remove(wanted)) { var returnedAt66 = text ?? string.Empty; if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.RemoveName:66", 2d, $"CustomSoundRules.RemoveName: returns {returnedAt66} (line 66)"); return returnedAt66; }
        { var returnedAt67 = string.Join(", ", names.ToArray()); if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.RemoveName:67", 2d, $"CustomSoundRules.RemoveName: returns {returnedAt67} (line 67)"); return returnedAt67; }
    }

    /// <summary>Expected outcome: the index of the longest name that the (normalised) sound name contains; -1 when none matches.</summary>
    internal static int BestMatch(IList<string> names, string sound)
    {
        if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.BestMatch", 2d, $"CustomSoundRules.BestMatch({(names == null ? 0 : names.Count)} name(s), sound={sound})");
        if (names == null || string.IsNullOrEmpty(sound)) return -1;
        int best = -1;
        for (int i = 0; i < names.Count; i++)
        {
            string n = names[i];
            if (!string.IsNullOrEmpty(n) && (sound.Contains(n) || sound.Contains(n.Replace(' ', '_'))) && (best < 0 || n.Length > names[best].Length)) best = i;
        }
        { var returnedAt81 = best; if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.BestMatch:81", 2d, $"CustomSoundRules.BestMatch: returns {returnedAt81} (line 81)"); return returnedAt81; }
    }

    /// <summary>Expected outcome: the loudness factor 0..1 of a mute level in percent (0 = full loudness); 1 when the level is not a number.</summary>
    internal static float Factor(float mute)
    {
        if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.Factor", 2d, $"CustomSoundRules.Factor(mute={mute})");
        var r = SoundMixRules.Factor(SoundMixRules.MinMute, mute);
        { var returnedAt89 = r.IsSuccess ? r.Value : 1f; if (RuleLog.IsOn()) RuleLog.Every("CustomSoundRules.Factor:89", 2d, $"CustomSoundRules.Factor: returns {returnedAt89} (line 89)"); return returnedAt89; }
    }
}
