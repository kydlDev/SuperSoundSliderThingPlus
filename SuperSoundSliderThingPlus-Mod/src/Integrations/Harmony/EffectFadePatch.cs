// EffectFadePatch.cs - A portal's "target found" hum is not a ZSFX: an EffectFade sets its AudioSource volume ...

using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Integrations.Harmony;

/// <summary>
///     A portal's "target found" hum is not a ZSFX: an EffectFade sets its AudioSource volume to intensity x base
///     volume on every Update (verified in the IL, 2026-11-10), so multiplying afterwards cannot compound. Only fades
///     that belong to a portal are touched (found once through the parent chain, then remembered); every other
///     EffectFade is left alone.
/// </summary>
[HarmonyPatch(typeof(EffectFade), "Update")]
internal static class EffectFadePatch
{
    private const double Number2 = 2d;

    private static readonly ConditionalWeakTable<EffectFade, Owner> Owners = new();
    private static readonly ConditionalWeakTable<EffectFade, Owner>.CreateValueCallback Find = FindOwner;

    [HarmonyPostfix]
    private static void Postfix(EffectFade __instance, AudioSource ___m_audioSource)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Owner.Postfix", Number2,
                $"Owner.Postfix(__instance={__instance}, ___m_audioSource={___m_audioSource})");
        }

        if (___m_audioSource == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Owner.Postfix:31", Number2,
                    $"Owner.Postfix: returns (line 31) - inputs (__instance={__instance}, " +
                    $"___m_audioSource={___m_audioSource})");
            }

            return;
        }

        if (!Owners.GetValue(__instance, Find).IsPortal)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Owner.Postfix:32", Number2,
                    $"Owner.Postfix: returns (line 32) - inputs (__instance={__instance}, " +
                    $"___m_audioSource={___m_audioSource})");
            }

            return;
        }

        float factor = SoundLevels.Factor(SoundCategory.Portal);
        if (factor < 1f)
        {
            ___m_audioSource.volume *= factor;
        }
    }

    private static Owner FindOwner(EffectFade fade)
    {
        bool portal = fade.GetComponentInParent<TeleportWorld>() != null;
        if (portal)
        {
            ModLog.Verbose("EffectFadePatch: '" + fade.gameObject.name + "' belongs to a portal -> " +
                           SoundCategory.Portal);
        }

        return new Owner { IsPortal = portal };
    }

    private sealed class Owner
    {
        internal bool IsPortal;
    }
}
