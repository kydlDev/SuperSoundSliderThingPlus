using System;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
/// Decides which slider a sound belongs to from two names the game gives us: the sound effect's own name (prefab or clip) and the name
/// of the creature / object that owns it. Names come from the ripped game assets (2026-11-10); the chicken love sound is the "sfx_love" child of the
/// "fx_hen_love" effect prefab (ripped assets, user 2026-11-10); the in-game recorder still has to confirm the runtime names. Pure: no Unity / Valheim types.
/// </summary>
internal static class SoundClassifier
{
    private static readonly string[] WeatherPrefabs = { "sfx_thunder", "sfx_mistlands_thunder", "sfx_distant thunder", "sfx_cinder_rain_hit" };
    private static readonly string[] WeatherClipWords = { "rain", "thunder", "blizzard", "mainwind", "windbreeze", "oneshots_wind" };
    private static readonly char[] OwnerSeparators = { '_', '(', ')', ' ', '-', '.' };
    private const string AmbientClipPrefix = "amb_", ShieldGeneratorWord = "shieldgenerator", PortalWord = "portal", WolfPupOwner = "wolf_cub", LoveWord = "love";
    private const string HenToken = "hen", ChickPrefix = "chick";

    /// <summary>Expected outcome: always a category; <see cref="SoundCategory.Effects"/> when nothing special matches. Null / empty names match nothing.</summary>
    internal static SoundCategory Classify(string soundName, string ownerName)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"SoundClassifier.Classify(soundName={soundName}, ownerName={ownerName})");
        string sound = Normalise(soundName);
        string owner = Normalise(ownerName);
        if (sound.Contains(ShieldGeneratorWord) || owner.Contains(ShieldGeneratorWord)) { var classify = SoundCategory.ShieldGenerator; if (RuleLog.IsOn()) RuleLog.Verbose($"SoundClassifier.Classify: returns {classify} (line 25)"); return classify; }
        if (sound.Contains(PortalWord) || owner.Contains(PortalWord)) { var classifyResult = SoundCategory.Portal; if (RuleLog.IsOn()) RuleLog.Verbose($"SoundClassifier.Classify: returns {classifyResult} (line 26)"); return classifyResult; }
        if (owner.Contains(WolfPupOwner)) { var classifyValue = SoundCategory.WolfPup; if (RuleLog.IsOn()) RuleLog.Verbose($"SoundClassifier.Classify: returns {classifyValue} (line 27)"); return classifyValue; }
        if (IsChickenLove(sound, owner)) { var classify2 = SoundCategory.ChickenLove; if (RuleLog.IsOn()) RuleLog.Verbose($"SoundClassifier.Classify: returns {classify2} (line 28)"); return classify2; }
        if (IsWeather(sound)) { var classify3 = SoundCategory.Weather; if (RuleLog.IsOn()) RuleLog.Verbose($"SoundClassifier.Classify: returns {classify3} (line 29)"); return classify3; }
        { var classify4 = SoundCategory.Effects; if (RuleLog.IsOn()) RuleLog.Verbose($"SoundClassifier.Classify: returns {classify4} (line 30)"); return classify4; }
    }

    private static bool IsChickenLove(string sound, string owner)
        => sound.Contains(LoveWord) && IsChickenOwner(owner);

    // owner names are whole-word checked: the hen's love effect is the root "fx_hen_love(Clone)", and "hen" must not match inside other words
    private static bool IsChickenOwner(string owner)
        => Array.Exists(owner.Split(OwnerSeparators, StringSplitOptions.RemoveEmptyEntries),
            token => token == HenToken || token.StartsWith(ChickPrefix, StringComparison.Ordinal));

    private static bool IsWeather(string sound)
        => Array.IndexOf(WeatherPrefabs, sound) >= 0
           || (sound.StartsWith(AmbientClipPrefix, StringComparison.Ordinal) && ContainsAny(sound, WeatherClipWords));

    private static bool ContainsAny(string text, string[] words)
        => Array.Exists(words, word => text.Contains(word));

    // instantiated objects are named "<prefab>(Clone)": the suffix is dropped so a prefab name matches exactly (found in game 2026-11-11: "sfx_thunder(Clone)" was not weather)
    // Stryker disable once String : the replacement text of the null guard is never read: both classifier inputs are only compared with Contains/Equals after this (equivalent mutant)
    private static string Normalise(string name) => string.IsNullOrEmpty(name) ? string.Empty : name.Replace("(Clone)", string.Empty).Replace("(clone)", string.Empty).Trim().ToLowerInvariant();
}
