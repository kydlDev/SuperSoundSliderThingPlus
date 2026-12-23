// LoudnessEstimate.cs - Running estimate of how loud one clip is (the mean power of the blocks heard while it ...

using System;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Running estimate of how loud one clip is (the mean power of the blocks heard while it played, each already
///     divided by the volume it played at, so it is the clip's own level - found in game 2026-11-11: most clips are
///     compressed or streamed and cannot be read, but AudioSource.GetOutputData is post-volume, so the level is learned
///     while the clip plays). Bounded: after <see cref="MaxBlocks" /> blocks it stops learning. Silent / invalid blocks
///     are ignored. Pure: no Unity / Valheim types.
/// </summary>
internal sealed class LoudnessEstimate
{
    private const double LogSeconds = 2d;

    internal const int MaxBlocks = 40;
    internal const int MinBlocks = 3;
    private double _sumPower;

    /// <summary>How many usable blocks were added.</summary>
    internal int Blocks { get; private set; }

    /// <summary>True when enough blocks were heard for <see cref="Rms" /> to be trusted.</summary>
    internal bool IsReady => Blocks >= MinBlocks;

    /// <summary>True while more blocks are wanted.</summary>
    internal bool WantsMore => Blocks < MaxBlocks;

    /// <summary>The clip's RMS level (0 until ready).</summary>
    internal float Rms => IsReady ? (float)Math.Sqrt(_sumPower / Blocks) : 0f;

    /// <summary>
    ///     Expected outcome: true when the block was used; false for a silent, negative, NaN / infinite block or when
    ///     full.
    /// </summary>
    internal bool Add(float blockRms)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LoudnessEstimate.Add", LogSeconds, $"LoudnessEstimate.Add(blockRms={blockRms})");
        }

        if (!WantsMore || float.IsNaN(blockRms) || float.IsInfinity(blockRms) || blockRms < LoudnessRules.SilenceBelow)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("LoudnessEstimate.Add:32", LogSeconds,
                    $"LoudnessEstimate.Add: returns false (line 32) - inputs (blockRms={blockRms})");
            }

            return false;
        }

        _sumPower += (double)blockRms * blockRms;
        Blocks++;
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("LoudnessEstimate.Add:35", LogSeconds,
                    $"LoudnessEstimate.Add: returns true (line 35) - inputs (blockRms={blockRms})");
            }

            return true;
        }
    }
}
