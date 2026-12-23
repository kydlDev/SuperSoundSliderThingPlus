// MusicFadeRules.cs - Pure maths of the POI music crossfade (1.0.4): how long, how far along, how loud the old track is
// ...

using System;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Music.Domain;

/// <summary>
///     Pure maths of the POI music crossfade (1.0.4): the fade time the player chose (0 to 6 whole seconds), how far a
///     fade has come and how loud the track that leaves is while the new one comes in. No Unity / Valheim types and no
///     ModLog (guard test): every branch is unit-tested.
/// </summary>
internal static class MusicFadeRules
{
    private const double LogSeconds = 2d;
    private const float Three = 3f;
    private const float TwoF = 2f;

    /// <summary>The shortest fade the player can choose: 0 = the game's own change of music.</summary>
    internal const int MinSeconds = 0;

    /// <summary>The longest fade the player can choose.</summary>
    internal const int MaxSeconds = 6;

    /// <summary>
    ///     Expected outcome: the chosen seconds inside 0..6 (a value outside the range, from a hand-edited file, is
    ///     pulled to the nearest end).
    /// </summary>
    internal static int ClampSeconds(int seconds)
    {
        int clamped = Math.Max(MinSeconds, Math.Min(MaxSeconds, seconds));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicFadeRules.ClampSeconds", LogSeconds,
                $"MusicFadeRules.ClampSeconds(seconds={seconds}): returns {clamped}");
        }

        return clamped;
    }

    /// <summary>
    ///     Expected outcome: how far a fade has come, 0..1. A fade of 0 seconds (or less) is done at once (1); a
    ///     negative elapsed time is the start (0).
    /// </summary>
    internal static float Progress(float elapsed, float seconds)
    {
        float progress = seconds <= 0f ? 1f : Math.Max(0f, Math.Min(1f, elapsed / seconds));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicFadeRules.Progress", LogSeconds,
                $"MusicFadeRules.Progress(elapsed={elapsed}, seconds={seconds}): returns {progress}");
        }

        return progress;
    }

    /// <summary>
    ///     Expected outcome: the factor (1 = the volume the old track had, 0 = gone) of the track that leaves at the
    ///     given progress. The same smooth curve the game uses for its own fades, so the two tracks cross without a dip
    ///     or a bump in the middle.
    /// </summary>
    internal static float LeavingFactor(float progress)
    {
        float p = Math.Max(0f, Math.Min(1f, progress));
        float factor = 1f - p * p * (Three - TwoF * p);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicFadeRules.LeavingFactor", LogSeconds,
                $"MusicFadeRules.LeavingFactor(progress={progress}): returns {factor}");
        }

        return factor;
    }

    /// <summary>
    ///     Expected outcome: true when a switch of POI music is faded by the mod: a fade time above 0, a track that is
    ///     playing, and a new track that differs from it. False = the game changes the music the way it always does.
    /// </summary>
    internal static bool ShouldCrossfade(int seconds, bool somethingPlaying, string currentName, string newName)
    {
        bool differs = !string.IsNullOrEmpty(newName) &&
                       !string.Equals(currentName, newName, StringComparison.Ordinal);
        bool crossfade = seconds > MinSeconds && somethingPlaying && differs;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MusicFadeRules.ShouldCrossfade", LogSeconds,
                $"MusicFadeRules.ShouldCrossfade(seconds={seconds}, playing={somethingPlaying}, " +
                $"current={currentName}, new={newName}): returns {crossfade}");
        }

        return crossfade;
    }
}
