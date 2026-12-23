// PoiTestHooks.cs - DrakesTestLab hooks for 1.0.3: POI music without overlap, the player's own sound ...

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using SuperSoundSliderThingPlus.Features.Music.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for 1.0.3: POI music without overlap, the player's own sound sliders and the list of heard
///     sounds. The POI hooks build two REAL MusicVolume components (the game's own class, so the Harmony patches on it
///     run) with two real track names from MusicMan's list, put them 5 m and 20 m from the player, and call the game's
///     own PlayMusic on them: what the test reads is MusicMan's location music, which the game sets.
/// </summary>
internal static class PoiTestHooks
{
    private const float VolumeRadius = 40f;
    private const float FarVolumeDistance = 20f;
    private const float NearVolumeDistance = 5f;
    private const int TracksNeeded = 2;

    // tracks the game itself ends or replaces within seconds (intro / respawn are stopped by
    // MusicMan.UpdateCurrentMusic, menu and combat belong to other states)
    private static readonly string[] NotForPoi =
        { "intro", "menu", "respawn", "combat", "wakeup", "boss", "sail", "ocean" };

    private static readonly List<GameObject> Volumes = new();
    private static readonly string[] Tracks = new string[2];
    private static readonly MethodInfo Play = AccessTools.Method(typeof(MusicVolume), "PlayMusic");
    private static readonly MethodInfo Stop = AccessTools.Method(typeof(MusicMan), "StopMusic");

    private static readonly AccessTools.FieldRef<MusicMan, string> Location =
        AccessTools.FieldRefAccess<MusicMan, string>("m_locationMusic");

    private static readonly AccessTools.FieldRef<MusicMan, string> EventMusic =
        AccessTools.FieldRefAccess<MusicMan, string>("m_randomEventMusic");

    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> Current =
        AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_currentMusic");

    private static readonly AccessTools.FieldRef<MusicMan, AudioSource> Source =
        AccessTools.FieldRefAccess<MusicMan, AudioSource>("m_musicSource");

    private static readonly AccessTools.FieldRef<MusicMan, List<MusicMan.NamedMusic>> Music =
        AccessTools.FieldRefAccess<MusicMan, List<MusicMan.NamedMusic>>("m_music");

    /// <summary>
    ///     Sets the overlap mode, forgets earlier volumes and builds A (5 m from the player) and B (20 m). Returns e.g.
    ///     "A=x B=y mode Closest".
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.poi.setup")]
    private static string Setup(string mode)
    {
        Teardown();
        MusicOverlapMode parsed;
        if (!Enum.TryParse(mode, true, out parsed))
        {
            return "Failed: unknown mode '" + mode + "'";
        }

        Player player = Player.m_localPlayer;
        MusicMan music = MusicMan.instance;
        if (player == null || music == null)
        {
            return "Failed: no player or MusicMan";
        }

        ModSettings.PoiOverlap.Value = parsed;
        int found = PickTracks(music);
        if (found < TracksNeeded)
        {
            return "Failed: MusicMan has fewer than two usable tracks";
        }

        Volumes.Add(Build("ssst_poiA", Tracks[0], player.transform.position + Vector3.right * NearVolumeDistance));
        Volumes.Add(Build("ssst_poiB", Tracks[1], player.transform.position + Vector3.right * FarVolumeDistance));
        ModLog.Info("PoiTestHooks: set up A=" + Tracks[0] + " (5 m) and B=" + Tracks[1] + " (20 m), mode " + parsed);
        return "A=" + Tracks[0] + " B=" + Tracks[1] + " mode " + parsed;
    }

    /// <summary>
    ///     Fills <see cref="Tracks" /> with two usable tracks of MusicMan. Expected outcome: how many were found.
    /// </summary>
    private static int PickTracks(MusicMan music)
    {
        int found = 0;
        foreach (MusicMan.NamedMusic track in Music(music))
        {
            bool usable = track != null && track.m_enabled && track.m_clips != null && track.m_clips.Length > 0;
            if (found < TracksNeeded && usable && IsUsable(track.m_name) && Array.IndexOf(Tracks, track.m_name) < 0)
            {
                Tracks[found++] = track.m_name;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiTestHooks.PickTracks: returns {found} usable track(s)");
        }

        return found;
    }

    /// <summary>
    ///     The game's own PlayMusic of volume "A" or "B", as when the player enters it. Returns what the mod decided:
    ///     "allowed", "blocked" or "no decision" (the patch never asked).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.poi.enter")]
    private static string Enter(string which)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiTestHooks.Enter(which={which})");
        }

        int at = -1;
        if (which == "A")
        {
            at = 0;
        }
        else if (which == "B")
        {
            at = 1;
        }
        else
        {
            // neither A nor B: at stays -1 and the check below fails the hook
        }

        if (at < 0 || at >= Volumes.Count || MusicMan.instance == null)
        {
            return "Failed: no volume '" + which + "'";
        }

        int before = PoiMusic.Decisions;
        Play.Invoke(Volumes[at].GetComponent<MusicVolume>(), null);
        string verdict = PoiMusic.LastAllowed ? "allowed" : "blocked";
        if (PoiMusic.Decisions == before)
        {
            verdict = "no decision";
        }

        return verdict;
    }

    /// <summary>Which volume's track is MusicMan's location music: "A", "B" or "none".</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.location")]
    private static string Located()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("PoiTestHooks.Located: called");
        }

        string location = MusicMan.instance != null ? Location(MusicMan.instance) : null;
        string located = "other: " + location;
        if (string.IsNullOrEmpty(location))
        {
            located = "none";
        }
        else if (location == Tracks[0])
        {
            located = "A";
        }
        else if (location == Tracks[1])
        {
            located = "B";
        }
        else
        {
            // another track: the "other: ..." text above stays
        }

        return located;
    }

    /// <summary>
    ///     Is the track of volume "A" or "B" going: playing now, or waiting in the game's queue (the game fades the old
    ///     music out first, about 8 s)?
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.poi.playing")]
    private static bool Playing(string which)
    {
        MusicMan music = MusicMan.instance;
        MusicMan.NamedMusic track = music != null ? Current(music) : null;
        AudioSource source = music != null ? Source(music) : null;
        string wanted = which == "A" ? Tracks[0] : Tracks[1];
        bool playing = PoiMusic.IsActive(music, wanted);
        string currentName = track != null ? track.m_name : "<none>";
        bool sourcePlaying = source != null && source.isPlaying;
        string sourceVolume = source != null
            ? source.volume.ToString("0.###", CultureInfo.InvariantCulture)
            : "<none>";
        string locationName = music != null ? Location(music) : "<none>";
        ModLog.Every("PoiTestHooks.playing", 1d, "PoiTestHooks.playing(" + which + "): wanted '" + wanted +
                                                 "', current '" + currentName + "', source playing " + sourcePlaying +
                                                 ", source volume " + sourceVolume + ", location '" + locationName +
                                                 "' -> " + playing);
        return playing;
    }

    /// <summary>Boss / event music on or off: MusicMan's event music is what the game plays for a boss fight.</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.boss")]
    private static string Boss(bool on)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiTestHooks.Boss(on={on})");
        }

        if (MusicMan.instance == null)
        {
            return "Failed: no MusicMan";
        }

        EventMusic(MusicMan.instance) = on ? "boss_ssst_test" : null;
        return on ? "boss music on" : "boss music off";
    }

    /// <summary>Stops the music, forgets the location music and removes the two volumes. Returns "clean".</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.reset")]
    private static string Reset()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("PoiTestHooks.Reset: called");
        }

        Teardown();
        return "clean";
    }

    private static bool IsUsable(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiTestHooks.IsUsable(name={name})");
        }

        if (string.IsNullOrEmpty(name) || MusicOverlapRules.IsBossTrack(name))
        {
            return false;
        }

        foreach (string word in NotForPoi)
        {
            if (name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }
        }

        return true;
    }

    private static GameObject Build(string name, string track, Vector3 at)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PoiTestHooks.Build(name={name}, track={track}, at={at})");
        }

        var go = new GameObject(name);
        go.transform.position = at;
        MusicVolume volume = go.AddComponent<MusicVolume>();
        volume.m_musicName = track;
        volume.m_radius = VolumeRadius;
        volume.m_musicChance = 1f;
        volume.m_musicCanRepeat = true;
        volume.m_maxPlaysPerActivation = 0;
        // a real POI that is inside its range asks for its track every frame; the game clears the location once per
        // second otherwise
        volume.m_loopMusic = true;
        AccessTools.FieldRefAccess<MusicVolume, bool>("m_lastWasInside")(volume) = true;
        return go;
    }

    private static void Teardown()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("PoiTestHooks.Teardown: called");
        }

        MusicMan music = MusicMan.instance;
        if (music != null)
        {
            EventMusic(music) = null;
            Location(music) = null;
            Stop.Invoke(music, null);
        }

        foreach (GameObject go in Volumes)
        {
            if (go != null)
            {
                Object.Destroy(go);
            }
        }

        Volumes.Clear();
        Array.Clear(Tracks, 0, Tracks.Length);
        PoiMusic.Caller = null;
        PoiMusic.ForgetTrack();
    }
}
