// LoudnessRules.cs - Pure loudness-matching maths (D-005 step 2): the loudness of a clip is the RMS of a ...

using System;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Pure loudness-matching maths (D-005 step 2): the loudness of a clip is the RMS of a window of its samples, and
///     the gain that brings it to the target is target / measured, kept inside [min, max] so a very quiet clip is never
///     boosted into noise and a loud one is never cut to nothing. No Unity / Valheim types and no ModLog (guard test):
///     every branch is unit-tested.
/// </summary>
internal static class LoudnessRules
{
    private const double LogSeconds = 2d;

    internal const string NotMeasurable = "no usable measurement",
        BadLimits = "gain limits are not valid",
        Limited = "limited to the gain range",
        Exact = "exact";

    internal const float SilenceBelow = 0.0001f;

    /// <summary>
    ///     Expected outcome: Success with the RMS (0..1+) of the first `count` samples; Rejected for no samples or a
    ///     null array.
    /// </summary>
    internal static OperationResponse<float> Rms(float[] samples, int count)
    {
        // Stryker disable once Equality : equivalent - count 0 gives 0 / 0 = NaN, which RmsOf rejects with the same
        // reason
        bool unusable = samples == null || count <= 0 || count > samples.Length;
        OperationResponse<float> rms = unusable
            ? OperationResponse<float>.Rejected(NotMeasurable)
            : RmsOf(samples, count);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LoudnessRules.Rms", LogSeconds,
                $"LoudnessRules.Rms(samples={samples}, count={count}): returns {rms} (unusable={unusable})");
        }

        return rms;
    }

    private static OperationResponse<float> RmsOf(float[] samples, int count)
    {
        double sum = 0;
        for (int i = 0; i < count; i++)
        {
            double s = samples[i];
            sum += s * s;
        }

        double rms = Math.Sqrt(sum / count);
        bool valid = !double.IsNaN(rms) && !double.IsInfinity(rms);
        OperationResponse<float> measured = valid
            ? OperationResponse<float>.Success((float)rms, Exact)
            : OperationResponse<float>.Rejected(NotMeasurable);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LoudnessRules.RmsOf", LogSeconds,
                $"LoudnessRules.RmsOf(count={count}): returns {measured} (rms={rms})");
        }

        return measured;
    }

    /// <summary>
    ///     Expected outcome: Success with the gain (reason says whether the range limited it); a silent or invalid
    ///     measurement gives Success 1 (the clip is left alone) - never a huge boost; Rejected when the target or the
    ///     limits are not valid numbers (min &gt; max, min &lt;= 0).
    /// </summary>
    internal static OperationResponse<float> Gain(float measuredRms, float targetRms, float minGain, float maxGain)
    {
        OperationResponse<float> gainResult;
        if (LimitsInvalid(targetRms, minGain, maxGain))
        {
            gainResult = OperationResponse<float>.Rejected(BadLimits);
        }
        else if (!IsNumber(measuredRms) || measuredRms < SilenceBelow)
        {
            gainResult = OperationResponse<float>.Success(1f, NotMeasurable);
        }
        else
        {
            gainResult = Limit(targetRms / measuredRms, minGain, maxGain);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LoudnessRules.Gain", LogSeconds,
                $"LoudnessRules.Gain(measuredRms={measuredRms}, targetRms={targetRms}, minGain={minGain}, " +
                $"maxGain={maxGain}): returns {gainResult}");
        }

        return gainResult;
    }

    private static bool LimitsInvalid(float targetRms, float minGain, float maxGain)
    {
        bool targetBad = !IsNumber(targetRms) || targetRms <= 0f;
        bool limitsBad = !IsNumber(minGain) || !IsNumber(maxGain) || minGain <= 0f || minGain > maxGain;
        bool invalid = targetBad || limitsBad;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"LoudnessRules.LimitsInvalid(target={targetRms}, min={minGain}, max={maxGain}): returns {invalid}");
        }

        return invalid;
    }

    private static OperationResponse<float> Limit(float gain, float minGain, float maxGain)
    {
        // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
        float limited = Math.Min(Math.Max(gain, minGain), maxGain);
        var limit =
            OperationResponse<float>.Success(limited, FloatCompare.Same(limited, gain) ? Exact : Limited);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LoudnessRules.Limit", LogSeconds,
                $"LoudnessRules.Limit(gain={gain}, min={minGain}, max={maxGain}): returns {limit}");
        }

        return limit;
    }

    private static bool IsNumber(float value)
    {
        bool isNumberResult = !float.IsNaN(value) && !float.IsInfinity(value);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LoudnessRules.IsNumber: returns {isNumberResult}");
        }

        return isNumberResult;
    }
}
