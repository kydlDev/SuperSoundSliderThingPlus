// MasterVolumeRules.cs - Pure maths between the game's master volume (0 = silent, 1 = full, the player's ...

using System;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Pure maths between the game's master volume (0 = silent, 1 = full, the player's in-game slider) and this mod's
///     master MUTE level (0 = full loudness, 100 = muted): they are the same control seen from two sides, so mute = (1
///     - volume) x 100 (D-017). No Unity / Valheim types and no ModLog (guard test).
/// </summary>
internal static class MasterVolumeRules
{
    private const double LogSeconds = 2d;

    internal const float SameWithin = 0.05f;
    internal const string NotANumber = "not a number";
    internal const string Clamped = "clamped into range";
    internal const string InRange = "in range";

    /// <summary>
    ///     Expected outcome: Success with the mute level 0..100 (one decimal) for a game volume; the volume is clamped
    ///     into 0..1; Rejected for NaN / infinity.
    /// </summary>
    internal static OperationResponse<float> MuteFromVolume(float volume)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MasterVolumeRules.MuteFromVolume", LogSeconds,
                $"MasterVolumeRules.MuteFromVolume(volume={volume})");
        }

        if (!IsNumber(volume))
        {
            var muteFromVolume = OperationResponse<float>.Rejected(NotANumber);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MasterVolumeRules.MuteFromVolume:20", LogSeconds,
                    $"MasterVolumeRules.MuteFromVolume: returns {muteFromVolume} (line 20)");
            }

            return muteFromVolume;
        }

        // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
        float v = Math.Min(Math.Max(volume, 0f), 1f);
        float mute = (float)Math.Round((1f - v) * 100f, 1);
        {
            var muteFromVolumeResult =
                OperationResponse<float>.Success(mute, FloatCompare.Same(v, volume) ? InRange : Clamped);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MasterVolumeRules.MuteFromVolume:24", LogSeconds,
                    $"MasterVolumeRules.MuteFromVolume: returns {muteFromVolumeResult} (line 24)");
            }

            return muteFromVolumeResult;
        }
    }

    /// <summary>
    ///     Expected outcome: Success with the game volume 0..1 for a mute level; the level is clamped into 0..100;
    ///     Rejected for NaN / infinity.
    /// </summary>
    internal static OperationResponse<float> VolumeFromMute(float mute)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MasterVolumeRules.VolumeFromMute(mute={mute})");
        }

        if (!IsNumber(mute))
        {
            var volumeFromMute = OperationResponse<float>.Rejected(NotANumber);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"MasterVolumeRules.VolumeFromMute: returns {volumeFromMute} (line 31)");
            }

            return volumeFromMute;
        }

        // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
        float m = Math.Min(Math.Max(mute, 0f), 100f);
        {
            var volumeFromMuteResult =
                OperationResponse<float>.Success(1f - m / 100f, FloatCompare.Same(m, mute) ? InRange : Clamped);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"MasterVolumeRules.VolumeFromMute: returns {volumeFromMuteResult} (line 34)");
            }

            return volumeFromMuteResult;
        }
    }

    /// <summary>
    ///     True when two mute levels are the same slider position (rounding noise of the float round trip is ignored).
    /// </summary>
    internal static bool SameMute(float a, float b)
    {
        bool sameMuteResult = Math.Abs(a - b) < SameWithin;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MasterVolumeRules.SameMute: returns {sameMuteResult}");
        }

        return sameMuteResult;
    }

    private static bool IsNumber(float value)
    {
        bool isNumberResult = !float.IsNaN(value) && !float.IsInfinity(value);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MasterVolumeRules.IsNumber: returns {isNumberResult}");
        }

        return isNumberResult;
    }
}
