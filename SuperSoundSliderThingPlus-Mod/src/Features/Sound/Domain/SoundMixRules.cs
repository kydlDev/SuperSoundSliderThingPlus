// SoundMixRules.cs - Pure volume maths (D-004): the master slider and every category slider are MUTE LEVELS ...

using System;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Pure volume maths (D-004): the master slider and every category slider are MUTE LEVELS in percent (0 = full
///     loudness, 100 = muted); the master scales every category, so the factors multiply. No Unity / Valheim types and
///     no ModLog (the guard test checks it): every branch is unit-tested.
/// </summary>
internal static class SoundMixRules
{
    private const double LogSeconds = 2d;

    internal const float MinMute = 0f;
    internal const float MaxMute = 100f;
    internal const float DefaultMute = 0f;
    internal const string NotANumber = "not a number";
    internal const string Clamped = "clamped into range";
    internal const string InRange = "in range";

    /// <summary>
    ///     Expected outcome: Success with the loudness factor 0..1 (1 = unchanged, 0 = silent); Rejected when a level
    ///     is NaN / infinity.
    /// </summary>
    internal static OperationResponse<float> Factor(float masterMute, float categoryMute)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("SoundMixRules.Factor", LogSeconds,
                $"SoundMixRules.Factor(masterMute={masterMute}, categoryMute={categoryMute})");
        }

        if (!IsNumber(masterMute) || !IsNumber(categoryMute))
        {
            var rejected = OperationResponse<float>.Rejected(NotANumber);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundMixRules.Factor:20", LogSeconds,
                    $"SoundMixRules.Factor: returns {rejected} (line 20)");
            }

            return rejected;
        }

        float master = Clamp(masterMute);
        float category = Clamp(categoryMute);
        bool clamped = !FloatCompare.Same(master, masterMute) || !FloatCompare.Same(category, categoryMute);
        float factor = (1f - master / MaxMute) * (1f - category / MaxMute);
        {
            var factorResult = OperationResponse<float>.Success(factor, clamped ? Clamped : InRange);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundMixRules.Factor:25", LogSeconds,
                    $"SoundMixRules.Factor: returns {factorResult} (line 25)");
            }

            return factorResult;
        }
    }

    /// <summary>
    ///     Expected outcome: Success with the level clamped into 0..100 (reason says whether it was clamped); Rejected
    ///     for NaN / infinity.
    /// </summary>
    internal static OperationResponse<float> Level(float requested)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundMixRules.Level(requested={requested})");
        }

        if (!IsNumber(requested))
        {
            var rejected = OperationResponse<float>.Rejected(NotANumber);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"SoundMixRules.Level: returns {rejected} (line 32)");
            }

            return rejected;
        }

        float level = Clamp(requested);
        {
            var levelResult =
                OperationResponse<float>.Success(level, FloatCompare.Same(level, requested) ? InRange : Clamped);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"SoundMixRules.Level: returns {levelResult} (line 34)");
            }

            return levelResult;
        }
    }

    /// <summary>
    ///     Master, Music and Sound Effects are the "Game menu sounds" group; every other slider is a "Special
    ///     adjustment" (user 2026-11-17).
    /// </summary>
    internal static bool IsMenuSlider(SoundSlider slider)
    {
        bool isMenuSliderResult =
            slider == SoundSlider.Master || slider == SoundSlider.Music || slider == SoundSlider.Effects;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundMixRules.IsMenuSlider: returns {isMenuSliderResult}");
        }

        return isMenuSliderResult;
    }

    /// <summary>
    ///     Does the slider work now? Its group's [General] Enable switch decides (<paramref name="menuOn" /> for the
    ///     menu group, <paramref name="specialOn" /> for the rest).
    /// </summary>
    internal static bool GroupOn(SoundSlider slider, bool menuOn, bool specialOn)
    {
        bool groupOnResult = IsMenuSlider(slider) ? menuOn : specialOn;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundMixRules.GroupOn: returns {groupOnResult}");
        }

        return groupOnResult;
    }

    private static bool IsNumber(float value)
    {
        bool isNumberResult = !float.IsNaN(value) && !float.IsInfinity(value);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundMixRules.IsNumber: returns {isNumberResult}");
        }

        return isNumberResult;
    }

    // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
    private static float Clamp(float mute)
    {
        float clampResult = Math.Min(Math.Max(mute, MinMute), MaxMute);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundMixRules.Clamp: returns {clampResult}");
        }

        return clampResult;
    }
}
