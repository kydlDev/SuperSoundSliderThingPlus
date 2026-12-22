// MusicFields.cs - Reads of MusicMan's private state for the music extras (1.1.0): the track that plays, the ...

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     Reads of MusicMan's private state for the music extras (1.1.0): the track that plays, the one that waits, the
///     location track, the event track and the audio source. Field names checked in the game's code 2026-12-22
///     (MusicMan.UpdateMusic, HandleLocationMusic, HandleEventMusic).
/// </summary>
internal static class MusicFields
{
    private static readonly AccessTools.FieldRef<MusicMan, string> LocationField =
        AccessTools.FieldRefAccess<MusicMan, string>("m_locationMusic");

    private static readonly AccessTools.FieldRef<MusicMan, string> EventField =
        AccessTools.FieldRefAccess<MusicMan, string>("m_randomEventMusic");

    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> CurrentField =
        AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_currentMusic");

    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> QueuedField =
        AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_queuedMusic");

    private static readonly AccessTools.FieldRef<MusicMan, AudioSource> SourceField =
        AccessTools.FieldRefAccess<MusicMan, AudioSource>("m_musicSource");

    /// <summary>The audio source the game plays its music on.</summary>
    internal static AudioSource SourceOf(MusicMan music)
    {
        AudioSource source = music == null ? null : SourceField(music);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.SourceOf(music={music}): returns {source}");
        }

        return source;
    }

    /// <summary>The track that plays now (null = none).</summary>
    internal static MusicMan.NamedMusic CurrentOf(MusicMan music)
    {
        MusicMan.NamedMusic current = music == null ? null : CurrentField(music);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.CurrentOf(music={music}): returns {current?.m_name}");
        }

        return current;
    }

    /// <summary>The track that waits for the old one to fade (null = none).</summary>
    internal static MusicMan.NamedMusic QueuedOf(MusicMan music)
    {
        MusicMan.NamedMusic queued = music == null ? null : QueuedField(music);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.QueuedOf(music={music}): returns {queued?.m_name}");
        }

        return queued;
    }

    /// <summary>The location track the game was last asked for (null / empty = none).</summary>
    internal static string LocationOf(MusicMan music)
    {
        string location = music == null ? null : LocationField(music);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.LocationOf(music={music}): returns {location}");
        }

        return location;
    }

    /// <summary>Is boss music going (the current track or the location track is a boss track)?</summary>
    internal static bool BossPlaying(MusicMan music)
    {
        MusicMan.NamedMusic current = CurrentOf(music);
        bool boss = music != null && (MusicOverlapRules.IsBossTrack(current?.m_name) ||
                                      MusicOverlapRules.IsBossTrack(LocationOf(music)));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.BossPlaying(music={music}): returns {boss}");
        }

        return boss;
    }

    /// <summary>Is an event track set (raids and other random events)?</summary>
    internal static bool EventActive(MusicMan music)
    {
        bool active = music != null && !string.IsNullOrEmpty(EventField(music));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.EventActive(music={music}): returns {active}");
        }

        return active;
    }

    /// <summary>Forgets the event track so the game does not play it. Expected outcome: true when one was set.</summary>
    internal static bool ClearEvent(MusicMan music)
    {
        bool cleared = EventActive(music);
        if (cleared)
        {
            EventField(music) = null;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.ClearEvent(music={music}): returns {cleared}");
        }

        return cleared;
    }

    /// <summary>
    ///     The names of the point of interest tracks: every track of the game except boss tracks, the fixed ones
    ///     (start, respawn, fight, home) and the tracks the weather plays for the biomes and times of day
    ///     (<see cref="MusicNameRules.PoiOnly" />).
    /// </summary>
    internal static List<string> PoiTrackNames(MusicMan music)
    {
        var environment = new HashSet<string>();
        if (EnvMan.instance != null && EnvMan.instance.m_environments != null)
        {
            foreach (EnvSetup setup in EnvMan.instance.m_environments)
            {
                AddNames(environment, setup.m_musicMorning, setup.m_musicDay, setup.m_musicEvening,
                    setup.m_musicNight);
            }
        }

        List<string> poi = MusicNameRules.PoiOnly(TrackNames(music), environment);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.PoiTrackNames(music={music}): returns {poi.Count} name(s), " +
                           $"{environment.Count} weather track(s) left out");
        }

        return poi;
    }

    private static int AddNames(HashSet<string> names, params string[] more)
    {
        foreach (string name in more)
        {
            if (!string.IsNullOrEmpty(name))
            {
                names.Add(name);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicFields.AddNames", 2d, $"MusicFields.AddNames: returns {names.Count}");
        }

        return names.Count;
    }
    /// <summary>The names of every track the game has (empty when the game has none yet).</summary>
    internal static List<string> TrackNames(MusicMan music)
    {
        var names = new List<string>();
        if (music != null && music.m_music != null)
        {
            foreach (MusicMan.NamedMusic track in music.m_music)
            {
                if (track != null && !string.IsNullOrEmpty(track.m_name))
                {
                    names.Add(track.m_name);
                }
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.TrackNames(music={music}): returns {names.Count} name(s)");
        }

        return names;
    }
}
