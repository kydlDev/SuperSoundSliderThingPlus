using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using SuperSoundSliderThingPlus.Features.Music.Infrastructure;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
/// DrakesTestLab hooks for 1.0.3: POI music without overlap, the player's own sound sliders and the list of heard sounds. The POI hooks build two REAL
/// MusicVolume components (the game's own class, so the Harmony patches on it run) with two real track names from MusicMan's list, put them 5 m and
/// 20 m from the player, and call the game's own PlayMusic on them: what the test reads is MusicMan's location music, which the game sets.
/// </summary>
internal static class PoiTestHooks
{
    // tracks the game itself ends or replaces within seconds (intro / respawn are stopped by MusicMan.UpdateCurrentMusic, menu and combat belong to other states)
    private static readonly string[] NotForPoi = { "intro", "menu", "respawn", "combat", "wakeup", "boss", "sail", "ocean" };
    private static readonly List<GameObject> Volumes = new List<GameObject>();
    private static readonly string[] Tracks = new string[2];
    private static readonly MethodInfo Play = AccessTools.Method(typeof(MusicVolume), "PlayMusic");
    private static readonly MethodInfo Stop = AccessTools.Method(typeof(MusicMan), "StopMusic");
    private static readonly AccessTools.FieldRef<MusicMan, string> Location = AccessTools.FieldRefAccess<MusicMan, string>("m_locationMusic");
    private static readonly AccessTools.FieldRef<MusicMan, string> EventMusic = AccessTools.FieldRefAccess<MusicMan, string>("m_randomEventMusic");
    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> Current = AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_currentMusic");
    private static readonly AccessTools.FieldRef<MusicMan, AudioSource> Source = AccessTools.FieldRefAccess<MusicMan, AudioSource>("m_musicSource");
    private static readonly AccessTools.FieldRef<MusicMan, List<MusicMan.NamedMusic>> Music = AccessTools.FieldRefAccess<MusicMan, List<MusicMan.NamedMusic>>("m_music");

    /// <summary>Sets the overlap mode, forgets earlier volumes and builds A (5 m from the player) and B (20 m). Returns e.g. "A=x B=y mode Closest".</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.setup")]
    static string Setup(string mode)
    {
        Teardown();
        MusicOverlapMode parsed;
        if (!Enum.TryParse(mode, true, out parsed)) return "Failed: unknown mode '" + mode + "'";
        Player player = Player.m_localPlayer;
        MusicMan music = MusicMan.instance;
        if (player == null || music == null) return "Failed: no player or MusicMan";
        ModSettings.PoiOverlap.Value = parsed;
        int found = 0;
        foreach (MusicMan.NamedMusic track in Music(music))
        {
            if (found < 2 && track != null && track.m_enabled && track.m_clips != null && track.m_clips.Length > 0 && IsUsable(track.m_name) && Array.IndexOf(Tracks, track.m_name) < 0)
                Tracks[found++] = track.m_name;
        }

        if (found < 2) return "Failed: MusicMan has fewer than two usable tracks";
        Volumes.Add(Build("ssst_poiA", Tracks[0], player.transform.position + Vector3.right * 5f));
        Volumes.Add(Build("ssst_poiB", Tracks[1], player.transform.position + Vector3.right * 20f));
        ModLog.Info("PoiTestHooks: set up A=" + Tracks[0] + " (5 m) and B=" + Tracks[1] + " (20 m), mode " + parsed);
        return "A=" + Tracks[0] + " B=" + Tracks[1] + " mode " + parsed;
    }

    /// <summary>The game's own PlayMusic of volume "A" or "B", as when the player enters it. Returns what the mod decided: "allowed", "blocked" or "no decision" (the patch never asked).</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.enter")]
    static string Enter(string which)
    {
        int at = which == "A" ? 0 : which == "B" ? 1 : -1;
        if (at < 0 || at >= Volumes.Count || MusicMan.instance == null) return "Failed: no volume '" + which + "'";
        int before = PoiMusic.Decisions;
        Play.Invoke(Volumes[at].GetComponent<MusicVolume>(), null);
        return PoiMusic.Decisions == before ? "no decision" : PoiMusic.LastAllowed ? "allowed" : "blocked";
    }

    /// <summary>Which volume's track is MusicMan's location music: "A", "B" or "none".</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.location")]
    static string Located()
    {
        string location = MusicMan.instance != null ? Location(MusicMan.instance) : null;
        return string.IsNullOrEmpty(location) ? "none" : location == Tracks[0] ? "A" : location == Tracks[1] ? "B" : "other: " + location;
    }

    /// <summary>Is the track of volume "A" or "B" going: playing now, or waiting in the game's queue (the game fades the old music out first, about 8 s)?</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.playing")]
    static bool Playing(string which)
    {
        MusicMan music = MusicMan.instance;
        MusicMan.NamedMusic track = music != null ? Current(music) : null;
        AudioSource source = music != null ? Source(music) : null;
        string wanted = which == "A" ? Tracks[0] : Tracks[1];
        bool playing = PoiMusic.IsActive(music, wanted);
        ModLog.Every("PoiTestHooks.playing", 1d, "PoiTestHooks.playing(" + which + "): wanted '" + wanted + "', current '" + (track != null ? track.m_name : "<none>") + "', source playing "
            + (source != null && source.isPlaying) + ", source volume " + (source != null ? source.volume.ToString("0.###") : "<none>") + ", location '" + (music != null ? Location(music) : "<none>") + "' -> " + playing);
        return playing;
    }

    /// <summary>Boss / event music on or off: MusicMan's event music is what the game plays for a boss fight.</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.boss")]
    static string Boss(bool on)
    {
        if (MusicMan.instance == null) return "Failed: no MusicMan";
        EventMusic(MusicMan.instance) = on ? "boss_ssst_test" : null;
        return on ? "boss music on" : "boss music off";
    }

    /// <summary>Stops the music, forgets the location music and removes the two volumes. Returns "clean".</summary>
    [TestHook("SuperSoundSliderThingPlus.poi.reset")]
    static string Reset()
    {
        Teardown();
        return "clean";
    }

    private static bool IsUsable(string name)
    {
        if (string.IsNullOrEmpty(name) || MusicOverlapRules.IsBossTrack(name)) return false;
        foreach (string word in NotForPoi) if (name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return false;
        return true;
    }

    private static GameObject Build(string name, string track, Vector3 at)
    {
        var go = new GameObject(name);
        go.transform.position = at;
        var volume = go.AddComponent<MusicVolume>();
        volume.m_musicName = track;
        volume.m_radius = 40f;
        volume.m_musicChance = 1f;
        volume.m_musicCanRepeat = true;
        volume.m_maxPlaysPerActivation = 0;
        volume.m_loopMusic = true;   // a real POI that is inside its range asks for its track every frame; the game clears the location once per second otherwise
        AccessTools.FieldRefAccess<MusicVolume, bool>("m_lastWasInside")(volume) = true;
        return go;
    }

    private static void Teardown()
    {
        MusicMan music = MusicMan.instance;
        if (music != null)
        {
            EventMusic(music) = null;
            Location(music) = null;
            Stop.Invoke(music, null);
        }

        foreach (GameObject go in Volumes) if (go != null) UnityEngine.Object.Destroy(go);
        Volumes.Clear();
        Array.Clear(Tracks, 0, Tracks.Length);
        PoiMusic.Caller = null;
        PoiMusic.ForgetTrack();
    }
}
