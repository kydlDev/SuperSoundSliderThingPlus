// ClipMeter.cs - Learns how loud each AudioClip is while it plays. Most game clips are compressed in ...

using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Integrations.Valheim;

/// <summary>
///     Learns how loud each AudioClip is while it plays. Most game clips are compressed in memory or streamed, so their
///     samples cannot be read (AudioClip.GetData fails - found in game 2026-11-11); AudioSource.GetOutputData is the
///     source's output AFTER its volume (verified in game: half the volume gives half the RMS), so each block is
///     divided by the volume the source played at to get the clip's own level. One estimate per clip, remembered by
///     instance id, bounded. Reads audio only, never changes it. Main thread only.
/// </summary>
internal static class ClipMeter
{
    private const double LogSeconds = 2d;
    private const float Inaudible = 0.01f;

    internal const float Unknown = -1f;
    internal const int MaxClips = 4000;
    internal const int BlockSize = 1024;
    private static readonly Dictionary<int, LoudnessEstimate> Estimates = new();
    private static readonly float[] Block = new float[BlockSize];

    /// <summary>How many clips have an estimate.</summary>
    internal static int Count => Estimates.Count;

    /// <summary>
    ///     Expected outcome: adds one block of the source's output to its clip's estimate (true) or does nothing
    ///     (false: no clip, not playing, volume too low to divide by, full).
    /// </summary>
    internal static bool Observe(AudioSource source, float playedVolume)
    {
        bool added = false;
        bool unplayable = source == null || source.clip == null || !source.isPlaying || playedVolume < Inaudible;
        LoudnessEstimate estimate = unplayable ? null : EstimateFor(source.clip, true);
        if (estimate != null && estimate.WantsMore)
        {
            added = AddBlock(source, estimate, playedVolume);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipMeter.Observe", LogSeconds,
                $"ClipMeter.Observe(source={source}, playedVolume={playedVolume}): returns {added}");
        }

        return added;
    }

    /// <summary>
    ///     Adds one block of the source's output to the estimate. Expected outcome: true when it was added.
    /// </summary>
    private static bool AddBlock(AudioSource source, LoudnessEstimate estimate, float playedVolume)
    {
        source.GetOutputData(Block, 0);
        OperationResponse<float> rms = LoudnessRules.Rms(Block, Block.Length);
        bool added = rms.IsSuccess && estimate.Add(rms.Value / playedVolume);
        if (added && estimate.Blocks == LoudnessEstimate.MaxBlocks)
        {
            ModLog.Verbose("ClipMeter: '" + source.clip.name + "' learned, rms " +
                           estimate.Rms.ToString("F4", CultureInfo.InvariantCulture) + " from " + estimate.Blocks +
                           " blocks");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipMeter.AddBlock", LogSeconds,
                $"ClipMeter.AddBlock(clip={source.clip.name}, playedVolume={playedVolume}): returns {added}");
        }

        return added;
    }

    /// <summary>Expected outcome: the clip's level once enough was heard, otherwise <see cref="Unknown" />.</summary>
    internal static float RmsOf(AudioClip clip)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipMeter.RmsOf", LogSeconds, $"ClipMeter.RmsOf(clip={clip})");
        }

        LoudnessEstimate estimate = clip == null ? null : EstimateFor(clip, false);
        {
            float rmsOf = estimate != null && estimate.IsReady ? estimate.Rms : Unknown;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipMeter.RmsOf:45", LogSeconds, $"ClipMeter.RmsOf: returns {rmsOf} (line 45)");
            }

            return rmsOf;
        }
    }

    /// <summary>Forgets every estimate (tests).</summary>
    internal static bool Clear()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ClipMeter.Clear: forgetting {Estimates.Count} clip estimate(s)");
        }

        Estimates.Clear();
        {
            bool clear = Estimates.Count == 0;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ClipMeter.Clear: returns {clear} (line 53)");
            }

            return clear;
        }
    }

    private static LoudnessEstimate EstimateFor(AudioClip clip, bool create)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipMeter.EstimateFor", LogSeconds, $"ClipMeter.EstimateFor(clip={clip}, create={create})");
        }

        int id = clip.GetInstanceID();
        LoudnessEstimate estimate;
        if (Estimates.TryGetValue(id, out estimate))
        {
            LoudnessEstimate estimateFor = estimate;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipMeter.EstimateFor:61", LogSeconds,
                    $"ClipMeter.EstimateFor: returns {estimateFor} (line 61)");
            }

            return estimateFor;
        }

        if (!create || Estimates.Count >= MaxClips)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipMeter.EstimateFor:62", LogSeconds,
                    $"ClipMeter.EstimateFor: returns null (line 62) - inputs (clip={clip}, create={create})");
            }

            return null;
        }

        estimate = new LoudnessEstimate();
        Estimates[id] = estimate;
        {
            LoudnessEstimate estimateForResult = estimate;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipMeter.EstimateFor:65", LogSeconds,
                    $"ClipMeter.EstimateFor: returns {estimateForResult} (line 65)");
            }

            return estimateForResult;
        }
    }
}
