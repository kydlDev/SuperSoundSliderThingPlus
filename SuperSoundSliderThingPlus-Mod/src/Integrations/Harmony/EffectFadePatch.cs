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
///     volume on every Update (verified in the IL, 2026-11-10), so multiplying afterwards cannot compound; when another
///     mod skips that Update, ScaledVolume keeps the unscaled volume. Only fades that belong to a portal are touched
///     (found once through the parent chain, then remembered); every other EffectFade is left alone.
/// </summary>
[HarmonyPatch(typeof(EffectFade), "Update")]
internal static class EffectFadePatch
{
    private const double LogSeconds = 2d;

    private static readonly ConditionalWeakTable<EffectFade, Owner> Owners = new();
    private static readonly ConditionalWeakTable<EffectFade, Owner>.CreateValueCallback Find = FindOwner;

    [HarmonyPostfix]
    private static void Postfix(EffectFade __instance, AudioSource ___m_audioSource, bool __runOriginal)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Owner.Postfix", LogSeconds,
                $"Owner.Postfix(__instance={__instance}, ___m_audioSource={___m_audioSource}, " +
                $"__runOriginal={__runOriginal})");
        }

        if (___m_audioSource == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Owner.Postfix:31", LogSeconds,
                    $"Owner.Postfix: returns (line 31) - inputs (__instance={__instance}, " +
                    $"___m_audioSource={___m_audioSource})");
            }

            return;
        }

        Owner owner = Owners.GetValue(__instance, Find);
        if (!owner.IsPortal)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Owner.Postfix:32", LogSeconds,
                    $"Owner.Postfix: returns (line 32) - inputs (__instance={__instance}, " +
                    $"___m_audioSource={___m_audioSource})");
            }

            return;
        }

        // a finished fade is not updated any more with FiresEasyBakeMeshes: the source then holds our own last volume
        float now = ___m_audioSource.volume;
        owner.Base = ScaledVolume.BaseOf(__runOriginal, now, owner.Base, owner.Written);
        owner.Written = Mathf.Clamp01(owner.Base * SoundLevels.Factor(SoundCategory.Portal));
        if (!FloatCompare.Same(owner.Written, now))
        {
            ___m_audioSource.volume = owner.Written;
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
        internal float Base; // the volume the game set
        internal bool IsPortal;
        internal float Written; // the volume after the mod scaled it
    }
}
