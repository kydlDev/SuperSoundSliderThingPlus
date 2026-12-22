// FloatCompare.cs - Float comparison with a tolerance (never == on floats). No Unity / Valheim types

using System;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>Float comparison with a tolerance (never == on floats). No Unity / Valheim types.</summary>
internal static class FloatCompare
{
    internal const float Tolerance = 1e-6f;
    private const double Number2 = 2d;

    /// <summary>Expected outcome: true when the two values differ by less than <see cref="Tolerance" />.</summary>
    internal static bool Same(float a, float b)
    {
        bool sameResult = Math.Abs(a - b) < Tolerance;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("FloatCompare.Same", Number2, $"FloatCompare.Same: returns {sameResult}");
        }

        return sameResult;
    }
}
