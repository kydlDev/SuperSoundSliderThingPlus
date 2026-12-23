// MusicExtrasPatch.cs - The music extras (1.0.4): the track that plays all the time, the fade between two point ...

using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Infrastructure;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Integrations.Harmony;

/// <summary>
///     The music extras (1.0.4). After the game decided its music for the frame (UpdateCurrentMusic) the always-play
///     track is asked for when it is not playing; around MusicMan.StartMusic(NamedMusic) the crossfade takes the old
///     track over and makes the game start the new one at once; after UpdateMusic the fades move on, and the player's
///     own music file is loaded, played and kept in front of the game's silent source. Each part decides for itself
///     whether its setting is on.
/// </summary>
[HarmonyPatch]
internal static class MusicExtrasPatch
{
    private const double LogSeconds = 2d;

    /// <summary>Raids and boss fights come before every other music: held back for the always-play track.</summary>
    [HarmonyPatch(typeof(MusicMan), "HandleEventMusic")]
    [HarmonyPrefix]
    private static bool EventMusic(MusicMan __instance, ref bool __result)
    {
        bool held = AlwaysMusic.HoldsEvent(__instance);
        if (held)
        {
            __result = false;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicExtrasPatch.EventMusic", LogSeconds, $"MusicExtrasPatch.EventMusic: returns {!held}");
        }

        return !held;
    }

    [HarmonyPatch(typeof(MusicMan), "UpdateCurrentMusic")]
    [HarmonyPostfix]
    private static void DecidedMusic(MusicMan __instance)
    {
        bool asked = AlwaysMusic.Tick(__instance);
        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicExtrasPatch.DecidedMusic", LogSeconds, $"MusicExtrasPatch.DecidedMusic: returns " +
                                                                      $"{asked}");
        }
    }

    [HarmonyPatch(typeof(MusicMan), "StartMusic", typeof(MusicMan.NamedMusic))]
    [HarmonyPrefix]
    private static void StartsTrack(MusicMan __instance, MusicMan.NamedMusic music,
        out MusicCrossfade.Snapshot __state)
    {
        __state = MusicCrossfade.Before(__instance, music);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicExtrasPatch.StartsTrack(music={music?.m_name}): state {__state != null}");
        }
    }

    [HarmonyPatch(typeof(MusicMan), "StartMusic", typeof(MusicMan.NamedMusic))]
    [HarmonyPostfix]
    private static void StartedTrack(MusicMan __instance, MusicMan.NamedMusic music, bool __result,
        MusicCrossfade.Snapshot __state)
    {
        bool faded = MusicCrossfade.After(__instance, music, __result, __state);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicExtrasPatch.StartedTrack(music={music?.m_name}): returns {faded}");
        }
    }

    [HarmonyPatch(typeof(MusicMan), "UpdateMusic")]
    [HarmonyPostfix]
    private static void UpdatedMusic(MusicMan __instance)
    {
        int fading = MusicCrossfade.Tick(__instance, Time.unscaledDeltaTime);
        bool playing = ExternalMusic.Tick(__instance);
        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicExtrasPatch.UpdatedMusic", LogSeconds,
                $"MusicExtrasPatch.UpdatedMusic: returns fading={fading}, external={playing}");
        }
    }
}
