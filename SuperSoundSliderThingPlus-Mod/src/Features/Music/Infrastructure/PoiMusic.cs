// PoiMusic.cs - POI music without overlap (1.0.3). In the game every point of interest (MusicVolume) ...

using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     POI music without overlap (1.0.3). In the game every point of interest (MusicVolume) sets MusicMan's location
///     music when the player enters it (and again every frame while it loops), so two POIs close together interrupt
///     each other. The patch on MusicMan.LocationMusic asks <see cref="Allow" /> first: the volume that is calling is
///     known from <see cref="Caller" /> (set by the patches on MusicVolume.Update / PlayMusic), the volumes the player
///     is inside come from the registry (MusicVolume.Awake / OnDestroy). The decision itself is the pure
///     <see cref="MusicOverlapRules" />.
/// </summary>
internal static class PoiMusic
{
    private const float Number100 = 100f;
    private const double Number5 = 5d;
    private const double Number2 = 2d;

    private const float GraceSeconds = 2f; // from "the POI's track was allowed" to the game's next frame that queues it
    private static readonly List<MusicVolume> Volumes = new();

    private static readonly AccessTools.FieldRef<MusicVolume, bool> Inside =
        AccessTools.FieldRefAccess<MusicVolume, bool>("m_lastWasInside");

    private static readonly AccessTools.FieldRef<MusicMan, string> LocationName =
        AccessTools.FieldRefAccess<MusicMan, string>("m_locationMusic");

    private static readonly AccessTools.FieldRef<MusicMan, string> EventName =
        AccessTools.FieldRefAccess<MusicMan, string>("m_randomEventMusic");

    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> CurrentTrack =
        AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_currentMusic");

    private static readonly AccessTools.FieldRef<MusicMan, AudioSource> Source =
        AccessTools.FieldRefAccess<MusicMan, AudioSource>("m_musicSource");

    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> QueuedTrack =
        AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_queuedMusic");

    private static string _lastOutcome = string.Empty;
    private static string _poiTrack = string.Empty;
    private static float _poiTrackAt = -100f;

    /// <summary>The volume whose Update / PlayMusic is running right now (null outside of them).</summary>
    internal static MusicVolume Caller { get; set; }

    /// <summary>
    ///     How many requests were decided so far, and the last answer (tests read them: the game clears its location
    ///     music within frames, the decision stays).
    /// </summary>
    internal static int Decisions { get; private set; }

    internal static bool LastAllowed { get; private set; }

    /// <summary>How many volumes are known (tests).</summary>
    internal static int Registered => Volumes.Count;

    internal static bool Register(MusicVolume volume)
    {
        if (volume == null || Volumes.Contains(volume))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"PoiMusic.Register: returns false (line 35) - inputs (volume={volume})");
            }

            return false;
        }

        Volumes.Add(volume);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.Register: '{volume.name}' music '{volume.m_musicName}' ({Volumes.Count} known)");
        }

        return true;
    }

    internal static bool Unregister(MusicVolume volume)
    {
        bool removed = Volumes.Remove(volume);
        if (Caller == volume)
        {
            Caller = null;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.Unregister: removed={removed} ({Volumes.Count} known)");
        }

        return removed;
    }

    /// <summary>
    ///     Called before MusicMan.LocationMusic(name). Expected outcome: true = let the game set the location music;
    ///     false = skip this request. A request to stop (empty name) always goes through.
    /// </summary>
    internal static bool Allow(MusicMan music, string name)
    {
        bool allow = !Applies(music, name) || Decide(music, name);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.Allow(music={music}, name={name}): returns {allow}");
        }

        return allow;
    }

    /// <summary>Does the POI music rule take part in this request at all (feature on, a name to start)?</summary>
    private static bool Applies(MusicMan music, string name)
    {
        bool applies = MusicFeature.Running && ModSettings.PoiMusicOn && music != null && !string.IsNullOrEmpty(name);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.Applies(music={music}, name={name}): returns {applies}");
        }

        return applies;
    }

    /// <summary>The overlap rule for one request: remembers an allowed track and reports the decision.</summary>
    private static bool Decide(MusicMan music, string name)
    {
        MusicVolume caller = Caller;
        Player player = Player.m_localPlayer;
        Vector3 at = player != null ? player.transform.position : Vector3.zero;
        MusicMan.NamedMusic track = CurrentTrack(music);
        string current = track != null ? track.m_name : null;
        bool boss = IsBossNow(music, current);
        bool otherPlaying = OtherPoiTrackActive(music, name, current, Source(music));
        float own = caller != null && player != null ? Vector3.Distance(caller.transform.position, at) : 0f;
        float nearest = MusicOverlapRules.NoOther;
        if (caller != null && player != null)
        {
            // a request without a known volume (the proximity fade) cannot be compared by distance
            nearest = NearestOther(caller, name, at);
        }

        MusicOverlapMode mode = ModSettings.PoiOverlap != null
            ? ModSettings.PoiOverlap.Value
            : MusicOverlapMode.Closest;
        bool allow = MusicOverlapRules.Allow(mode, boss, otherPlaying, own, nearest);
        if (allow)
        {
            _poiTrack = name;
            _poiTrackAt = Time.unscaledTime;
        }

        Decisions++;
        LastAllowed = allow;
        Report(name, allow, Inputs(mode, boss, otherPlaying, own, nearest, current));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"PoiMusic.Decide(name={name}): returns {allow} (boss={boss}, other playing={otherPlaying})");
        }

        return allow;
    }

    /// <summary>Is boss / event music going (the current track, the location track or an event)?</summary>
    private static bool IsBossNow(MusicMan music, string current)
    {
        bool boss = MusicOverlapRules.IsBossTrack(current) || MusicOverlapRules.IsBossTrack(LocationName(music)) ||
                    !string.IsNullOrEmpty(EventName(music));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.IsBossNow(current={current}): returns {boss}");
        }

        return boss;
    }

    /// <summary>
    ///     Is a track of ANOTHER point of interest still going: playing now, waiting in the game's queue (the game
    ///     fades the old music out for several seconds before a new track starts), or allowed a moment ago? That is
    ///     what KeepPlaying protects. Expected outcome: true while the last allowed POI track is active and is not
    ///     <paramref name="name" />.
    /// </summary>
    internal static bool OtherPoiTrackActive(MusicMan music, string name, string current, AudioSource source)
    {
        bool active = false;
        bool applies = !string.IsNullOrEmpty(_poiTrack) && _poiTrack != name;
        if (applies)
        {
            active = StillGoing(music, current, source);
            if (!active)
            {
                _poiTrack = string.Empty;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PoiMusic.Active", Number2,
                $"PoiMusic.OtherPoiTrackActive: returns {active} - last POI track '{_poiTrack}', asking for '{name}'" +
                $", allowed {Time.unscaledTime - _poiTrackAt:0.0}s ago");
        }

        return active;
    }

    /// <summary>
    ///     The last allowed POI track is playing, waiting in the game's queue or was allowed a moment ago.
    /// </summary>
    private static bool StillGoing(MusicMan music, string current, AudioSource source)
    {
        MusicMan.NamedMusic queued = QueuedTrack(music);
        bool playing = current == _poiTrack && source != null && source.isPlaying;
        bool waiting = queued != null && queued.m_name == _poiTrack;
        bool fresh = Time.unscaledTime - _poiTrackAt < GraceSeconds;
        bool going = playing || waiting || fresh;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"PoiMusic.StillGoing: returns {going} - playing={playing}, queued={waiting}, fresh={fresh}");
        }

        return going;
    }

    /// <summary>
    ///     Tests: is the track playing or waiting in the game's queue (what KeepPlaying treats as going)?
    /// </summary>
    internal static bool IsActive(MusicMan music, string track)
    {
        MusicMan.NamedMusic queued = music != null ? QueuedTrack(music) : null;
        MusicMan.NamedMusic now = music != null ? CurrentTrack(music) : null;
        AudioSource source = music != null ? Source(music) : null;
        bool queuedMatch = queued != null && queued.m_name == track;
        bool nowMatch = now != null && now.m_name == track && source != null && source.isPlaying;
        bool active = queuedMatch || nowMatch;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.IsActive: returns {active} for '{track}'");
        }

        return active;
    }

    private static float NearestOther(MusicVolume caller, string name, Vector3 at)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.NearestOther(caller={caller}, name={name}, at={at})");
        }

        float nearest = MusicOverlapRules.NoOther;
        for (int i = 0; i < Volumes.Count; i++)
        {
            MusicVolume v = Volumes[i];
            bool unusable = v == null || v == caller || string.IsNullOrEmpty(v.m_musicName);
            if (unusable || v.m_musicName == name || !Inside(v))
            {
                continue;
            }

            float d = Vector3.Distance(v.transform.position, at);
            if (d < nearest)
            {
                nearest = d;
            }
        }

        {
            float nearestOtherResult = nearest;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"PoiMusic.NearestOther: returns {nearestOtherResult} (line 86)");
            }

            return nearestOtherResult;
        }
    }

    private static void Report(string name, bool allow, string inputs)
    {
        string outcome = (allow ? "allowed " : "blocked ") + name;
        if (outcome != _lastOutcome)
        {
            _lastOutcome = outcome;
            ModLog.Info("PoiMusic: " + outcome + " - " + inputs);
        }
        else if (RuleLog.IsOn())
        {
            ModLog.Every("PoiMusic.Allow." + name, Number5, "PoiMusic: " + outcome + " (again) - " + inputs);
        }
        else
        {
            // the same outcome again and debug logging is off: nothing to write
        }
    }

    /// <summary>The numbers behind one decision as one text (for the log line).</summary>
    private static string Inputs(MusicOverlapMode mode, bool boss, bool otherPlaying, float own, float nearest,
        string current)
    {
        string nearestText = float.IsInfinity(nearest)
            ? "<none>"
            : nearest.ToString("0.#", CultureInfo.InvariantCulture) + "m";
        string currentText = string.IsNullOrEmpty(current) ? "<none>" : current;
        string inputs = "mode=" + mode + ", boss=" + boss + ", otherPoiPlaying=" + otherPlaying + ", own=" +
                        own.ToString("0.#", CultureInfo.InvariantCulture) + "m, nearestOther=" + nearestText +
                        ", playing=" + currentText;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.Inputs: returns {inputs}");
        }

        return inputs;
    }

    /// <summary>
    ///     Tests: forgets which POI track was allowed last (a new test starts without the one before it).
    /// </summary>
    internal static bool ForgetTrack()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.ForgetTrack(): forgetting '{_poiTrack}'");
        }

        _poiTrack = string.Empty;
        _poiTrackAt = -Number100;
        {
            bool cleared = _poiTrack.Length == 0;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"PoiMusic.ForgetTrack: returns {cleared}");
            }

            return cleared;
        }
    }

    /// <summary>Tests: forgets the volumes and the last outcome.</summary>
    internal static bool Reset()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PoiMusic.Reset(): forgetting {Volumes.Count} volume(s)");
        }

        Volumes.Clear();
        Caller = null;
        _lastOutcome = string.Empty;
        _poiTrack = string.Empty;
        _poiTrackAt = -Number100;
        {
            bool reset = Volumes.Count == 0;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"PoiMusic.Reset: returns {reset} (line 109)");
            }

            return reset;
        }
    }
}
