// SoundLevels.cs - The one place where the player's slider values meet the pure maths: reads the config ...

using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Integrations.Valheim;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

/// <summary>
///     The one place where the player's slider values meet the pure maths: reads the config at call time (PROJECT_RULES
///     17: no caching, so a change applies at once) and asks <see cref="SoundMixRules" /> for the loudness factor of a
///     category. Inert (factor
///     1) while the sound feature is not running (mod switched off).
/// </summary>
internal static class SoundLevels
{
    private const double LogSeconds = 2d;

    /// <summary>
    ///     Expected outcome: a factor 0..1 (1 = the sound is left alone). Never throws; a rejected level (NaN) leaves
    ///     the sound alone.
    /// </summary>
    internal static float Factor(SoundCategory category)
    {
        SoundFeature feature = SoundFeature.Instance;
        if (feature == null || !feature.Running || ModSettings.MasterMute == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundLevels.Factor:21", LogSeconds,
                    $"SoundLevels.Factor: returns 1f (line 21) - inputs (category={category})");
            }

            return 1f;
        }

        // a group whose [General] Enable switch is off leaves its sounds alone (user 2026-11-17)
        if (!SoundMixRules.GroupOn(ToSlider(category), ModSettings.MenuSoundsOn, ModSettings.SpecialOn))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundLevels.Factor:23", LogSeconds,
                    $"SoundLevels.Factor: returns 1f (line 23) - inputs (category={category})");
            }

            return 1f;
        }

        // the master mute is the game's own master volume (D-017): it already scales every sound through the mixer, so
        // only the category counts here
        OperationResponse<float> r = SoundMixRules.Factor(SoundMixRules.MinMute, MuteOf(category));
        if (!r.IsSuccess)
        {
            ModLog.Warn("SoundLevels: " + category + " factor rejected - " + r.Reason + " (the sound is left alone)");
        }

        return r.IsSuccess ? r.Value : 1f;
    }

    /// <summary>
    ///     Expected outcome: the factor 0..1 the game's master volume gives a sound that is routed past the mixer (1
    ///     while the feature is not running).
    /// </summary>
    internal static float UngroupedMasterFactor()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundLevels.UngroupedMasterFactor", LogSeconds,
                $"SoundLevels.UngroupedMasterFactor: feature={SoundFeature.Instance != null}, " +
                $"running={SoundFeature.Instance != null && SoundFeature.Instance.Running}");
        }

        SoundFeature feature = SoundFeature.Instance;
        if (feature == null || !feature.Running)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundLevels.UngroupedMasterFactor:35", LogSeconds,
                    $"SoundLevels.UngroupedMasterFactor: returns 1f (line 35) - when feature == null || " +
                    $"!feature.Running: feature={feature}");
            }

            return 1f;
        }

        {
            float sqrt = Mathf.Sqrt(GameVolume.Master());
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundLevels.UngroupedMasterFactor:36", LogSeconds,
                    $"SoundLevels.UngroupedMasterFactor: returns {sqrt} (line 36)");
            }

            return sqrt;
        }
    }

    /// <summary>The mute level (percent) of one category slider; 0 while the config is not bound yet.</summary>
    internal static float MuteOf(SoundCategory category)
    {
        float muteOfResult = Read(EntryOf(ToSlider(category)));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundLevels.MuteOf: returns {muteOfResult}");
        }

        return muteOfResult;
    }

    /// <summary>The config entry behind a slider (null while the config is not bound).</summary>
    internal static ConfigEntry<float> EntryOf(SoundSlider slider)
    {
        ConfigEntry<float> entry;
        switch (slider)
        {
            case SoundSlider.Master:
                entry = ModSettings.MasterMute;
                break;
            case SoundSlider.Weather:
                entry = ModSettings.WeatherMute;
                break;
            case SoundSlider.WolfPup:
                entry = ModSettings.WolfPupMute;
                break;
            case SoundSlider.ShieldGenerator:
                entry = ModSettings.ShieldGeneratorMute;
                break;
            case SoundSlider.ChickenLove:
                entry = ModSettings.ChickenLoveMute;
                break;
            case SoundSlider.Portal:
                entry = ModSettings.PortalMute;
                break;
            case SoundSlider.Music:
                entry = ModSettings.MusicMute;
                break;
            default:
                entry = ModSettings.EffectsMute;
                break;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundLevels.EntryOf", LogSeconds, $"SoundLevels.EntryOf(slider={slider}): returns {entry}");
        }

        return entry;
    }

    /// <summary>The mute level (percent) of a slider; 0 while the config is not bound yet.</summary>
    internal static float MuteOf(SoundSlider slider)
    {
        float muteOfResult = Read(EntryOf(slider));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundLevels.MuteOf: returns {muteOfResult}");
        }

        return muteOfResult;
    }

    private static SoundSlider ToSlider(SoundCategory category)
    {
        SoundSlider slider;
        switch (category)
        {
            case SoundCategory.Weather:
                slider = SoundSlider.Weather;
                break;
            case SoundCategory.WolfPup:
                slider = SoundSlider.WolfPup;
                break;
            case SoundCategory.ShieldGenerator:
                slider = SoundSlider.ShieldGenerator;
                break;
            case SoundCategory.ChickenLove:
                slider = SoundSlider.ChickenLove;
                break;
            case SoundCategory.Portal:
                slider = SoundSlider.Portal;
                break;
            default:
                slider = SoundSlider.Effects;
                break;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundLevels.ToSlider", LogSeconds,
                $"SoundLevels.ToSlider(category={category}): returns {slider}");
        }

        return slider;
    }

    private static float Read(ConfigEntry<float> entry)
    {
        float readResult = entry == null ? SoundMixRules.DefaultMute : entry.Value;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundLevels.Read: returns {readResult}");
        }

        return readResult;
    }
}
