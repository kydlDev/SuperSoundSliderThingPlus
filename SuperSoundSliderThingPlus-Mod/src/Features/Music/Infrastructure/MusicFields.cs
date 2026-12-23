// MusicFields.cs - Reads of MusicMan's private state for the music extras (1.0.4): the track that plays, the ...

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     Reads of MusicMan's private state for the music extras (1.0.4): the track that plays, the one that waits, the
///     location track, the event track and the audio source. Field names checked in the game's code 2026-12-22
///     (MusicMan.UpdateMusic, HandleLocationMusic, HandleEventMusic).
/// </summary>
internal static class MusicFields
{
    private const double LogSeconds = 2d;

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

    private static readonly AccessTools.FieldRef<MusicMan, float> ResetTimerField =
        AccessTools.FieldRefAccess<MusicMan, float>("m_resetMusicTimer");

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

    /// <summary>
    ///     Sets the location track directly (null = none), without the game's LocationMusic: the rules for points of
    ///     interest are for the game's own requests. The wait before the same track may start again is taken away too:
    ///     the game keeps it when "continuous music" is off.
    /// </summary>
    internal static void SetLocation(MusicMan music, string track)
    {
        LocationField(music) = track;
        ResetTimerField(music) = 0f;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFields.SetLocation(music={music}, track={track})");
        }
    }

    /// <summary>
    ///     The track of the event that runs now, boss fights included (null = none). Asked every frame.
    /// </summary>
    internal static string EventTrack()
    {
        RandEventSystem events = RandEventSystem.instance;
        string track = events == null ? null : events.GetMusicOverride();
        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicFields.EventTrack", LogSeconds, $"MusicFields.EventTrack: returns {track}");
        }

        return track;
    }

    /// <summary>Forgets the event track, so the game no longer lowers its other music for it.</summary>
    internal static void ForgetEvent(MusicMan music)
    {
        EventField(music) = null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicFields.ForgetEvent", LogSeconds, $"MusicFields.ForgetEvent(music={music})");
        }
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
