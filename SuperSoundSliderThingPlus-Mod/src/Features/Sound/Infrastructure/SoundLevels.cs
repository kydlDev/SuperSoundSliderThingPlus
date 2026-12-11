using BepInEx.Configuration;
using UnityEngine;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

/// <summary>
/// The one place where the player's slider values meet the pure maths: reads the config at call time (PROJECT_RULES 17: no caching, so a
/// change applies at once) and asks <see cref="SoundMixRules"/> for the loudness factor of a category. Inert (factor 1) while the sound
/// feature is not running (mod switched off).
/// </summary>
internal static class SoundLevels
{
    /// <summary>Expected outcome: a factor 0..1 (1 = the sound is left alone). Never throws; a rejected level (NaN) leaves the sound alone.</summary>
    internal static float Factor(SoundCategory category)
    {
        SoundFeature feature = SoundFeature.Instance;
        if (feature == null || !feature.Running || ModSettings.MasterMute == null) { if (RuleLog.IsOn()) ModLog.Every("SoundLevels.Factor:21", 2d, $"SoundLevels.Factor: returns 1f (line 21) - inputs (category={category})"); return 1f; }
        // a group whose [General] Enable switch is off leaves its sounds alone (user 2026-11-17)
        if (!SoundMixRules.GroupOn(ToSlider(category), ModSettings.MenuSoundsOn, ModSettings.SpecialOn)) { if (RuleLog.IsOn()) ModLog.Every("SoundLevels.Factor:23", 2d, $"SoundLevels.Factor: returns 1f (line 23) - inputs (category={category})"); return 1f; }
        // the master mute is the game's own master volume (D-017): it already scales every sound through the mixer, so only the category counts here
        var r = SoundMixRules.Factor(SoundMixRules.MinMute, MuteOf(category));
        if (!r.IsSuccess) ModLog.Warn("SoundLevels: " + category + " factor rejected - " + r.Reason + " (the sound is left alone)");
        return r.IsSuccess ? r.Value : 1f;
    }

    /// <summary>Expected outcome: the factor 0..1 the game's master volume gives a sound that is routed past the mixer (1 while the feature is not running).</summary>
    internal static float UngroupedMasterFactor()
    {
        if (RuleLog.IsOn()) ModLog.Every("SoundLevels.UngroupedMasterFactor", 2d, $"SoundLevels.UngroupedMasterFactor: feature={(SoundFeature.Instance != null)}, running={(SoundFeature.Instance != null && SoundFeature.Instance.Running)}");
        SoundFeature feature = SoundFeature.Instance;
        if (feature == null || !feature.Running) { if (RuleLog.IsOn()) ModLog.Every("SoundLevels.UngroupedMasterFactor:35", 2d, $"SoundLevels.UngroupedMasterFactor: returns 1f (line 35) - when feature == null || !feature.Running: feature={(feature)}"); return 1f; }
        { var sqrt = Mathf.Sqrt(Integrations.Valheim.GameVolume.Master()); if (RuleLog.IsOn()) ModLog.Every("SoundLevels.UngroupedMasterFactor:36", 2d, $"SoundLevels.UngroupedMasterFactor: returns {sqrt} (line 36)"); return sqrt; }
    }

    /// <summary>The mute level (percent) of one category slider; 0 while the config is not bound yet.</summary>
    internal static float MuteOf(SoundCategory category) => Read(EntryOf(ToSlider(category)));

    /// <summary>The config entry behind a slider (null while the config is not bound).</summary>
    internal static ConfigEntry<float> EntryOf(SoundSlider slider)
    {
        if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf", 2d, $"SoundLevels.EntryOf(slider={slider})");
        switch (slider)
        {
            case SoundSlider.Master: { var entryOf = ModSettings.MasterMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:48", 2d, $"SoundLevels.EntryOf: returns {entryOf} (line 48)"); return entryOf; }
            case SoundSlider.Weather: { var entryOfResult = ModSettings.WeatherMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:49", 2d, $"SoundLevels.EntryOf: returns {entryOfResult} (line 49)"); return entryOfResult; }
            case SoundSlider.WolfPup: { var entryOfValue = ModSettings.WolfPupMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:50", 2d, $"SoundLevels.EntryOf: returns {entryOfValue} (line 50)"); return entryOfValue; }
            case SoundSlider.ShieldGenerator: { var entryOf2 = ModSettings.ShieldGeneratorMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:51", 2d, $"SoundLevels.EntryOf: returns {entryOf2} (line 51)"); return entryOf2; }
            case SoundSlider.ChickenLove: { var entryOf3 = ModSettings.ChickenLoveMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:52", 2d, $"SoundLevels.EntryOf: returns {entryOf3} (line 52)"); return entryOf3; }
            case SoundSlider.Portal: { var entryOf4 = ModSettings.PortalMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:53", 2d, $"SoundLevels.EntryOf: returns {entryOf4} (line 53)"); return entryOf4; }
            case SoundSlider.Music: { var entryOf5 = ModSettings.MusicMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:54", 2d, $"SoundLevels.EntryOf: returns {entryOf5} (line 54)"); return entryOf5; }
            default: { var entryOf6 = ModSettings.EffectsMute; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.EntryOf:55", 2d, $"SoundLevels.EntryOf: returns {entryOf6} (line 55)"); return entryOf6; }
        }
    }

    /// <summary>The mute level (percent) of a slider; 0 while the config is not bound yet.</summary>
    internal static float MuteOf(SoundSlider slider) => Read(EntryOf(slider));

    private static SoundSlider ToSlider(SoundCategory category)
    {
        if (RuleLog.IsOn()) ModLog.Every("SoundLevels.ToSlider", 2d, $"SoundLevels.ToSlider(category={category})");
        switch (category)
        {
            case SoundCategory.Weather: { var toSlider = SoundSlider.Weather; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.ToSlider:67", 2d, $"SoundLevels.ToSlider: returns {toSlider} (line 67)"); return toSlider; }
            case SoundCategory.WolfPup: { var toSliderResult = SoundSlider.WolfPup; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.ToSlider:68", 2d, $"SoundLevels.ToSlider: returns {toSliderResult} (line 68)"); return toSliderResult; }
            case SoundCategory.ShieldGenerator: { var toSliderValue = SoundSlider.ShieldGenerator; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.ToSlider:69", 2d, $"SoundLevels.ToSlider: returns {toSliderValue} (line 69)"); return toSliderValue; }
            case SoundCategory.ChickenLove: { var toSlider2 = SoundSlider.ChickenLove; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.ToSlider:70", 2d, $"SoundLevels.ToSlider: returns {toSlider2} (line 70)"); return toSlider2; }
            case SoundCategory.Portal: { var toSlider3 = SoundSlider.Portal; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.ToSlider:71", 2d, $"SoundLevels.ToSlider: returns {toSlider3} (line 71)"); return toSlider3; }
            default: { var toSlider4 = SoundSlider.Effects; if (RuleLog.IsOn()) ModLog.Every("SoundLevels.ToSlider:72", 2d, $"SoundLevels.ToSlider: returns {toSlider4} (line 72)"); return toSlider4; }
        }
    }

    private static float Read(ConfigEntry<float> entry) => entry == null ? SoundMixRules.DefaultMute : entry.Value;
}
