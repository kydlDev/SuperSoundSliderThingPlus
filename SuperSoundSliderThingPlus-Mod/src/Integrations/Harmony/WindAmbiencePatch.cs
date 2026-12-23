// WindAmbiencePatch.cs - The wind loop belongs to the weather slider. AudioMan.UpdateWindAmbience sets the ...

using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Integrations.Harmony;

/// <summary>
///     The wind loop belongs to the weather slider. AudioMan.UpdateWindAmbience sets the loop's volume from the wind
///     intensity (an absolute Lerp, verified in the IL), so multiplying afterwards cannot compound.
/// </summary>
[HarmonyPatch(typeof(AudioMan), "UpdateWindAmbience")]
internal static class WindAmbiencePatch
{
    private const double LogSeconds = 2d;

    [HarmonyPostfix]
    private static void Postfix(AudioSource ___m_windLoopSource)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WindAmbiencePatch.Postfix", LogSeconds,
                $"WindAmbiencePatch.Postfix(___m_windLoopSource={___m_windLoopSource})");
        }

        if (___m_windLoopSource == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WindAmbiencePatch.Postfix:21", LogSeconds,
                    $"WindAmbiencePatch.Postfix: returns (line 21) - inputs " +
                    $"(___m_windLoopSource={___m_windLoopSource})");
            }

            return;
        }

        float factor = SoundLevels.Factor(SoundCategory.Weather);
        if (factor < 1f)
        {
            ___m_windLoopSource.volume *= factor;
        }
    }
}
