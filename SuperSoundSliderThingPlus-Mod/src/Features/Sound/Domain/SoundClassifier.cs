// SoundClassifier.cs - Decides which slider a sound belongs to from two names the game gives us: the sound ...

using System;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Decides which slider a sound belongs to from two names the game gives us: the sound effect's own name (prefab or
///     clip) and the name of the creature / object that owns it. Names come from the ripped game assets (2026-11-10);
///     the chicken love sound is the "sfx_love" child of the "fx_hen_love" effect prefab (ripped assets, user
///     2026-11-10); the in-game recorder still has to confirm the runtime names. Pure: no Unity / Valheim types.
/// </summary>
internal static class SoundClassifier
{
    private const string AmbientClipPrefix = "amb_",
        ShieldGeneratorWord = "shieldgenerator",
        PortalWord = "portal",
        WolfPupOwner = "wolf_cub",
        LoveWord = "love";

    private const string HenToken = "hen";
    private const string ChickPrefix = "chick";

    private static readonly string[] WeatherPrefabs =
        { "sfx_thunder", "sfx_mistlands_thunder", "sfx_distant thunder", "sfx_cinder_rain_hit" };

    private static readonly string[] WeatherClipWords =
        { "rain", "thunder", "blizzard", "mainwind", "windbreeze", "oneshots_wind" };

    private static readonly char[] OwnerSeparators = { '_', '(', ')', ' ', '-', '.' };

    /// <summary>
    ///     Expected outcome: always a category; <see cref="SoundCategory.Effects" /> when nothing special matches. Null
    ///     / empty names match nothing.
    /// </summary>
    internal static SoundCategory Classify(string soundName, string ownerName)
    {
        string sound = Normalise(soundName);
        string owner = Normalise(ownerName);
        SoundCategory category = SoundCategory.Effects;
        if (sound.Contains(ShieldGeneratorWord) || owner.Contains(ShieldGeneratorWord))
        {
            category = SoundCategory.ShieldGenerator;
        }
        else if (sound.Contains(PortalWord) || owner.Contains(PortalWord))
        {
            category = SoundCategory.Portal;
        }
        else if (owner.Contains(WolfPupOwner))
        {
            category = SoundCategory.WolfPup;
        }
        else if (IsChickenLove(sound, owner))
        {
            category = SoundCategory.ChickenLove;
        }
        else if (IsWeather(sound))
        {
            category = SoundCategory.Weather;
        }
        else
        {
            // nothing special matches: the category stays Effects
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"SoundClassifier.Classify(soundName={soundName}, ownerName={ownerName}): returns {category}");
        }

        return category;
    }

    private static bool IsChickenLove(string sound, string owner)
    {
        bool isChickenLoveResult = sound.Contains(LoveWord) && IsChickenOwner(owner);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundClassifier.IsChickenLove: returns {isChickenLoveResult}");
        }

        return isChickenLoveResult;
    }

    // owner names are whole-word checked: the hen's love effect is the root "fx_hen_love(Clone)", and "hen" must not
    // match inside other words
    private static bool IsChickenOwner(string owner)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundClassifier.IsChickenOwner(owner={owner})");
        }

        return Array.Exists(owner.Split(OwnerSeparators, StringSplitOptions.RemoveEmptyEntries),
            token => token == HenToken || token.StartsWith(ChickPrefix, StringComparison.Ordinal));
    }

    private static bool IsWeather(string sound)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundClassifier.IsWeather(sound={sound})");
        }

        return Array.IndexOf(WeatherPrefabs, sound) >= 0
               || (sound.StartsWith(AmbientClipPrefix, StringComparison.Ordinal) &&
                   ContainsAny(sound, WeatherClipWords));
    }

    private static bool ContainsAny(string text, string[] words)
    {
        bool containsAnyResult = Array.Exists(words, word => text.Contains(word));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundClassifier.ContainsAny: returns {containsAnyResult}");
        }

        return containsAnyResult;
    }

    // instantiated objects are named "<prefab>(Clone)": the suffix is dropped so a prefab name matches exactly (found
    // in game 2026-11-11: "sfx_thunder(Clone)" was not weather) Stryker disable once String : the replacement text of
    // the null guard is never read: both classifier inputs are only compared with Contains/Equals after this
    // (equivalent mutant)
    private static string Normalise(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundClassifier.Normalise(name={name})");
        }

        return string.IsNullOrEmpty(name)
            ? string.Empty
            : name.Replace("(Clone)", string.Empty).Replace("(clone)", string.Empty).Trim().ToLowerInvariant();
    }
}
