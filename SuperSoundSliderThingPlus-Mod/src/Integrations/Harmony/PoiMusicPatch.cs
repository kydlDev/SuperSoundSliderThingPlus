// PoiMusicPatch.cs - POI music without overlap (1.0.3). MusicVolume is the game's point of interest music: ...

using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Infrastructure;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

namespace SuperSoundSliderThingPlus.Integrations.Harmony;

/// <summary>
///     POI music without overlap (1.0.3). MusicVolume is the game's point of interest music: Awake / OnDestroy keep the
///     registry, Update / PlayMusic tell <see cref="PoiMusic" /> which volume is asking (PlayMusic runs inside Update,
///     so each puts back the caller it found), and the prefix on MusicMan.LocationMusic lets the request through or
///     skips it (IL checked 2026-12-01: MusicVolume.PlayMusic, Update, OnExitWide and UpdateProximityVolumes are the
///     only callers of MusicMan.LocationMusic). A track that starts is also written to the list of heard sounds ([Sound
///     list] Log Sounds).
/// </summary>
[HarmonyPatch]
internal static class PoiMusicPatch
{
    private const double LogSeconds = 2d;

    // This patch must stay FIRST in the class. LocationMusic is a one-line setter: when the patched PlayMusic / Update
    // below are compiled before it is patched, Mono copies the setter into them and this prefix is never called (found
    // 2026-12-22: the four poi-* lab tests answered "no decision").
    [HarmonyPatch(typeof(MusicMan), "LocationMusic")]
    [HarmonyPrefix]
    private static bool Location(MusicMan __instance, string name)
    {
        bool locationResult = !AlwaysMusic.Holds(__instance, name) && PoiMusic.Allow(__instance, name);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusicPatch.Location: returns {locationResult}");
        }

        return locationResult;
    }

    /// <summary>
    ///     The volume of a place whose music fades with the distance: not for the track that plays all the time.
    /// </summary>
    [HarmonyPatch(typeof(MusicVolume), "UpdateProximityVolumes")]
    [HarmonyPostfix]
    private static void ProximityVolume(ref float __result)
    {
        if (AlwaysMusic.Owns(MusicMan.instance))
        {
            __result = 1f;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PoiMusicPatch.ProximityVolume", LogSeconds,
                $"PoiMusicPatch.ProximityVolume: returns {__result}");
        }
    }

    [HarmonyPatch(typeof(MusicVolume), "Awake")]
    [HarmonyPostfix]
    private static void Awoke(MusicVolume __instance)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiMusicPatch.Awoke(__instance={__instance})");
        }

        PoiMusic.Register(__instance);
    }

    [HarmonyPatch(typeof(MusicVolume), "OnDestroy")]
    [HarmonyPrefix]
    private static void Destroyed(MusicVolume __instance)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiMusicPatch.Destroyed(__instance={__instance})");
        }

        PoiMusic.Unregister(__instance);
    }

    [HarmonyPatch(typeof(MusicVolume), "Update")]
    [HarmonyPrefix]
    private static void UpdateStarts(MusicVolume __instance, out MusicVolume __state)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PoiMusicPatch.UpdateStarts", LogSeconds, $"PoiMusicPatch.UpdateStarts(__instance=" +
                                                                    $"{__instance})");
        }

        __state = PoiMusic.Caller;
        PoiMusic.Caller = __instance;
    }

    [HarmonyPatch(typeof(MusicVolume), "Update")]
    [HarmonyPostfix]
    private static void UpdateEnds(MusicVolume __state)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PoiMusicPatch.UpdateEnds", LogSeconds, $"PoiMusicPatch.UpdateEnds(__state={__state})");
        }

        PoiMusic.Caller = __state;
    }

    [HarmonyPatch(typeof(MusicVolume), "PlayMusic")]
    [HarmonyPrefix]
    private static void PlayStarts(MusicVolume __instance, out MusicVolume __state)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiMusicPatch.PlayStarts(__instance={__instance})");
        }

        __state = PoiMusic.Caller;
        PoiMusic.Caller = __instance;
    }

    [HarmonyPatch(typeof(MusicVolume), "PlayMusic")]
    [HarmonyPostfix]
    private static void PlayEnds(MusicVolume __state)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiMusicPatch.PlayEnds(__state={__state})");
        }

        PoiMusic.Caller = __state;
    }

    /// <summary>
    ///     The track the game starts (StartMusic(NamedMusic)): written to the list of heard sounds while that is on.
    /// </summary>
    [HarmonyPatch(typeof(MusicMan), "StartMusic", typeof(MusicMan.NamedMusic))]
    [HarmonyPostfix]
    private static void Started(MusicMan.NamedMusic music)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusicPatch.Started(music={music})");
        }

        if (music != null && SoundList.On)
        {
            SoundList.Add(SoundList.KindMusic, music.m_name);
        }
    }
}
