// SweepTestHooks.cs - DrakesTestLab hooks for the all-sounds sweep (split from SoundTestHooks).

using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that start the all-sounds sweep and read its result (same rules as SoundTestHooks).
/// </summary>
internal static class SweepTestHooks
{
    /// <summary>
    ///     Starts the all-sounds sweep (every sound prefab is played for a few frames; one SWEEP line per sound in the
    ///     log).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.sweep.start")]
    private static bool SweepStart()
    {
        bool sweepStartResult = SoundSweeper.Begin();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SweepTestHooks.SweepStart: returns {sweepStartResult}");
        }

        return sweepStartResult;
    }

    /// <summary>Has the sweep finished?</summary>
    [TestHook("SuperSoundSliderThingPlus.sweep.done")]
    private static bool SweepDone()
    {
        bool sweepDoneResult = SoundSweeper.IsDone();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SweepTestHooks.SweepDone: returns {sweepDoneResult}");
        }

        return sweepDoneResult;
    }

    /// <summary>The sweep's result line.</summary>
    [TestHook("SuperSoundSliderThingPlus.sweep.summary")]
    private static string SweepSummary()
    {
        string sweepSummaryResult = SoundSweeper.State();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SweepTestHooks.SweepSummary: returns {sweepSummaryResult}");
        }

        return sweepSummaryResult;
    }
}
