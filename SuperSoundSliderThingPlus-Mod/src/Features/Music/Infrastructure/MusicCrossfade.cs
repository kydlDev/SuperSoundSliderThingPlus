// MusicCrossfade.cs - A fade between two point of interest tracks (1.0.4): the old track gets quieter while the new ...

using System.Collections.Generic;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using UnityEngine;
using UnityEngine.Audio;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     A fade between two point of interest tracks (1.0.4). The game fades the old track out and only then starts the
///     new one, so two points of interest never overlap but there is a quiet gap. With [Music] POI music fade seconds
///     above 0 the mod does it the other way: when the game starts a location track while another track plays, the
///     playing track is handed to a short-lived copy of the audio source that fades it out over the chosen time, the
///     game's own source is stopped so the game starts the new track at once, and the new track fades in over the same
///     time (its fade-in time is set for that one start and put back afterwards). The curves are the pure
///     <see cref="MusicFadeRules" />.
/// </summary>
internal static class MusicCrossfade
{
    private const double LogSeconds = 2d;
    private const float Silent = 0.001f;

    private static readonly List<Leaving> Leavers = new();
    private static readonly Dictionary<MusicMan.NamedMusic, float> Restore = new();
    private static readonly List<MusicMan.NamedMusic> Started = new(); // reused, so a fade allocates nothing per frame

    /// <summary>How many tracks are fading out right now (tests).</summary>
    internal static int Fading => Leavers.Count;

    /// <summary>
    ///     Called before the game starts a track. Expected outcome: what the playing track sounds like (null = no
    ///     crossfade: off, nothing audible is playing, or the new track is not a location track).
    /// </summary>
    internal static Snapshot Before(MusicMan music, MusicMan.NamedMusic next)
    {
        Snapshot snapshot = null;
        AudioSource source = MusicFields.SourceOf(music);
        MusicMan.NamedMusic current = MusicFields.CurrentOf(music);
        bool audible = source != null && source.isPlaying && source.clip != null && source.volume > Silent;
        bool location = next != null && MusicFields.LocationOf(music) == next.m_name;
        if (MusicSettings.On && location && MusicFade(MusicSettings.FadeSeconds, audible, current, next))
        {
            snapshot = new Snapshot(source, music.m_musicMixer);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicCrossfade.Before(music={music}, next={next?.m_name}): returns {snapshot != null}");
        }

        return snapshot;
    }

    /// <summary>
    ///     Called after the game started (or refused) a track. Expected outcome: true when the old track now fades out
    ///     on its own source and the new one starts at once.
    /// </summary>
    internal static bool After(MusicMan music, MusicMan.NamedMusic next, bool started, Snapshot before)
    {
        bool faded = false;
        if (before != null && started && next != null && MusicFields.QueuedOf(music) == next)
        {
            int seconds = MusicSettings.FadeSeconds;
            Leavers.Add(CreateLeaver(music, before, seconds));
            MusicFields.SourceOf(music).Stop();
            Restore[next] = next.m_fadeInTime;
            next.m_fadeInTime = seconds;
            faded = true;
            ModLog.Info($"MusicCrossfade: '{before.Clip.name}' fades out and '{next.m_name}' fades in over {seconds} " +
                        $"s");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicCrossfade.After(music={music}, next={next?.m_name}, started={started}): returns " +
                           $"{faded}");
        }

        return faded;
    }

    /// <summary>
    ///     Called every frame after the game's music update: moves every fade on and puts a track's own fade-in time
    ///     back once it has started. Expected outcome: how many tracks still fade out.
    /// </summary>
    internal static int Tick(MusicMan music, float dt)
    {
        for (int i = Leavers.Count - 1; i >= 0; i--)
        {
            if (Leavers[i].Advance(dt))
            {
                Leavers.RemoveAt(i);
            }
        }

        RestoreStarted(music);
        int fading = Leavers.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicCrossfade.Tick", LogSeconds, $"MusicCrossfade.Tick(dt={dt}): returns {fading}");
        }

        return fading;
    }

    private static Leaving CreateLeaver(MusicMan music, Snapshot before, int seconds)
    {
        var go = new GameObject("SuperSoundSliderThingPlus_MusicLeaving");
        go.transform.SetParent(music.transform, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.clip = before.Clip;
        source.loop = before.Loop;
        source.outputAudioMixerGroup = before.Group;
        source.spatialBlend = 0f;
        source.time = before.Time;
        source.volume = before.Volume;
        source.Play();
        var leaver = new Leaving(source, before.Volume, seconds);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicCrossfade.CreateLeaver(seconds={seconds}): returns {leaver}");
        }

        return leaver;
    }

    private static bool MusicFade(int seconds, bool audible, MusicMan.NamedMusic current, MusicMan.NamedMusic next)
    {
        bool fade = MusicFadeRules.ShouldCrossfade(seconds, audible, current?.m_name, next.m_name);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicCrossfade.MusicFade(seconds={seconds}): returns {fade}");
        }

        return fade;
    }

    private static void RestoreStarted(MusicMan music)
    {
        if (Restore.Count > 0)
        {
            MusicMan.NamedMusic queued = MusicFields.QueuedOf(music);
            Started.Clear();
            foreach (KeyValuePair<MusicMan.NamedMusic, float> pair in Restore)
            {
                if (pair.Key != queued)
                {
                    pair.Key.m_fadeInTime = pair.Value;
                    Started.Add(pair.Key);
                }
            }

            foreach (MusicMan.NamedMusic key in Started)
            {
                Restore.Remove(key);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("MusicCrossfade.RestoreStarted", LogSeconds,
                $"MusicCrossfade.RestoreStarted(music={music}): returns {Restore.Count} waiting");
        }
    }

    /// <summary>What the playing track sounds like when the game replaces it.</summary>
    internal sealed class Snapshot
    {
        internal Snapshot(AudioSource source, AudioMixerGroup group)
        {
            Clip = source.clip;
            Time = source.time;
            Volume = source.volume;
            Loop = source.loop;
            Group = group;

            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusicCrossfade.Snapshot: clip={Clip?.name}, time={Time}, volume={Volume}");
            }
        }

        internal AudioClip Clip { get; }

        internal float Time { get; }

        internal float Volume { get; }

        internal bool Loop { get; }

        internal AudioMixerGroup Group { get; }
    }

    /// <summary>One track that fades out on its own source.</summary>
    private sealed class Leaving
    {
        private readonly float _seconds;
        private readonly AudioSource _source;
        private readonly float _volume;
        private float _age;

        internal Leaving(AudioSource source, float volume, float seconds)
        {
            _source = source;
            _volume = volume;
            _seconds = seconds;

            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusicCrossfade.Leaving: volume={volume}, seconds={seconds}");
            }
        }

        /// <summary>Expected outcome: true when the fade is over and the source is gone.</summary>
        internal bool Advance(float dt)
        {
            _age += dt;
            float progress = MusicFadeRules.Progress(_age, _seconds);
            bool done = _source == null || progress >= 1f;
            if (_source != null)
            {
                _source.volume = _volume * MusicFadeRules.LeavingFactor(progress);
            }

            if (done && _source != null)
            {
                _source.Stop();
                Object.Destroy(_source.gameObject);
            }

            if (RuleLog.IsOn())
            {
                RuleLog.Every("MusicCrossfade.Leaving.Advance", LogSeconds,
                    $"MusicCrossfade.Leaving.Advance(dt={dt}): returns {done} (progress={progress})");
            }

            return done;
        }
    }
}
