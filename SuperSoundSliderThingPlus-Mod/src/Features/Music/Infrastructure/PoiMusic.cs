using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using SuperSoundSliderThingPlus.Core;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
/// POI music without overlap (1.0.3). In the game every point of interest (MusicVolume) sets MusicMan's location music when the player enters it (and
/// again every frame while it loops), so two POIs close together interrupt each other. The patch on MusicMan.LocationMusic asks <see cref="Allow"/>
/// first: the volume that is calling is known from <see cref="Caller"/> (set by the patches on MusicVolume.Update / PlayMusic), the volumes the player
/// is inside come from the registry (MusicVolume.Awake / OnDestroy). The decision itself is the pure <see cref="MusicOverlapRules"/>.
/// </summary>
internal static class PoiMusic
{
    private static readonly List<MusicVolume> Volumes = new List<MusicVolume>();
    private static readonly AccessTools.FieldRef<MusicVolume, bool> Inside = AccessTools.FieldRefAccess<MusicVolume, bool>("m_lastWasInside");
    private static readonly AccessTools.FieldRef<MusicMan, string> LocationName = AccessTools.FieldRefAccess<MusicMan, string>("m_locationMusic");
    private static readonly AccessTools.FieldRef<MusicMan, string> EventName = AccessTools.FieldRefAccess<MusicMan, string>("m_randomEventMusic");
    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> CurrentTrack = AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_currentMusic");
    private static readonly AccessTools.FieldRef<MusicMan, AudioSource> Source = AccessTools.FieldRefAccess<MusicMan, AudioSource>("m_musicSource");
    private static readonly AccessTools.FieldRef<MusicMan, MusicMan.NamedMusic> QueuedTrack = AccessTools.FieldRefAccess<MusicMan, MusicMan.NamedMusic>("m_queuedMusic");
    private const float GraceSeconds = 2f;   // from "the POI's track was allowed" to the game's next frame that queues it
    private static string _lastOutcome = string.Empty, _poiTrack = string.Empty;
    private static float _poiTrackAt = -100f;

    /// <summary>The volume whose Update / PlayMusic is running right now (null outside of them).</summary>
    internal static MusicVolume Caller { get; set; }

    /// <summary>How many requests were decided so far, and the last answer (tests read them: the game clears its location music within frames, the decision stays).</summary>
    internal static int Decisions { get; private set; }

    internal static bool LastAllowed { get; private set; }

    /// <summary>How many volumes are known (tests).</summary>
    internal static int Registered { get { return Volumes.Count; } }

    internal static bool Register(MusicVolume volume)
    {
        if (volume == null || Volumes.Contains(volume)) { if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Register: returns false (line 35) - inputs (volume={volume})"); return false; }
        Volumes.Add(volume);
        if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Register: '{volume.name}' music '{volume.m_musicName}' ({Volumes.Count} known)");
        return true;
    }

    internal static bool Unregister(MusicVolume volume)
    {
        bool removed = Volumes.Remove(volume);
        if (Caller == volume) Caller = null;
        if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Unregister: removed={removed} ({Volumes.Count} known)");
        return removed;
    }

    /// <summary>
    /// Called before MusicMan.LocationMusic(name). Expected outcome: true = let the game set the location music; false = skip this request.
    /// A request to stop (empty name) always goes through.
    /// </summary>
    internal static bool Allow(MusicMan music, string name)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Allow(music={music}, name={name})");
        MusicVolume caller = Caller;
        if (!MusicFeature.Running || !ModSettings.PoiMusicOn || music == null || string.IsNullOrEmpty(name)) { if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Allow: returns true (line 57) - inputs (music={music}, name={name})"); return true; }
        Player player = Player.m_localPlayer;
        Vector3 at = player != null ? player.transform.position : Vector3.zero;
        MusicMan.NamedMusic track = CurrentTrack(music);
        string current = track != null ? track.m_name : null;
        string location = LocationName(music);
        AudioSource source = Source(music);
        bool boss = MusicOverlapRules.IsBossTrack(current) || MusicOverlapRules.IsBossTrack(location) || !string.IsNullOrEmpty(EventName(music));
        bool otherPlaying = OtherPoiTrackActive(music, name, current, source);
        float own = caller != null && player != null ? Vector3.Distance(caller.transform.position, at) : 0f;
        float nearest = player != null ? NearestOther(caller, name, at) : MusicOverlapRules.NoOther;
        if (caller == null) nearest = MusicOverlapRules.NoOther;   // a request without a known volume (the proximity fade) cannot be compared by distance
        MusicOverlapMode mode = ModSettings.PoiOverlap != null ? ModSettings.PoiOverlap.Value : MusicOverlapMode.Closest;
        bool allow = MusicOverlapRules.Allow(mode, boss, otherPlaying, own, nearest);
        if (allow) { _poiTrack = name; _poiTrackAt = Time.unscaledTime; }
        Decisions++;
        LastAllowed = allow;
        Report(name, allow, mode, boss, otherPlaying, own, nearest, current);
        { var returnedAt72 = allow; if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Allow: returns {returnedAt72} (line 72)"); return returnedAt72; }
    }

    /// <summary>
    /// Is a track of ANOTHER point of interest still going: playing now, waiting in the game's queue (the game fades the old music out for several seconds before a
    /// new track starts), or allowed a moment ago? That is what KeepPlaying protects. Expected outcome: true while the last allowed POI track is active and is not <paramref name="name"/>.
    /// </summary>
    internal static bool OtherPoiTrackActive(MusicMan music, string name, string current, AudioSource source)
    {
        if (string.IsNullOrEmpty(_poiTrack) || _poiTrack == name) { if (RuleLog.IsOn()) ModLog.Every("PoiMusic.Active", 2d, $"PoiMusic.OtherPoiTrackActive: returns false - last POI track '{_poiTrack}', asking for '{name}'"); return false; }
        MusicMan.NamedMusic queued = QueuedTrack(music);
        bool playing = current == _poiTrack && source != null && source.isPlaying;
        bool waiting = queued != null && queued.m_name == _poiTrack;
        bool fresh = Time.unscaledTime - _poiTrackAt < GraceSeconds;
        bool active = playing || waiting || fresh;
        if (!active) _poiTrack = string.Empty;
        { if (RuleLog.IsOn()) ModLog.Every("PoiMusic.Active", 2d, $"PoiMusic.OtherPoiTrackActive: returns {active} - last POI track playing={playing}, queued={waiting}, allowed {Time.unscaledTime - _poiTrackAt:0.0}s ago"); return active; }
    }

    /// <summary>Tests: is the track playing or waiting in the game's queue (what KeepPlaying treats as going)?</summary>
    internal static bool IsActive(MusicMan music, string track)
    {
        MusicMan.NamedMusic queued = music != null ? QueuedTrack(music) : null;
        MusicMan.NamedMusic now = music != null ? CurrentTrack(music) : null;
        AudioSource source = music != null ? Source(music) : null;
        bool active = (queued != null && queued.m_name == track) || (now != null && now.m_name == track && source != null && source.isPlaying);
        if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.IsActive: returns {active} for '{track}'");
        return active;
    }

    private static float NearestOther(MusicVolume caller, string name, Vector3 at)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.NearestOther(caller={caller}, name={name}, at={at})");
        float nearest = MusicOverlapRules.NoOther;
        for (int i = 0; i < Volumes.Count; i++)
        {
            MusicVolume v = Volumes[i];
            if (v == null || v == caller || string.IsNullOrEmpty(v.m_musicName) || v.m_musicName == name || !Inside(v)) continue;
            float d = Vector3.Distance(v.transform.position, at);
            if (d < nearest) nearest = d;
        }
        { var returnedAt86 = nearest; if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.NearestOther: returns {returnedAt86} (line 86)"); return returnedAt86; }
    }

    private static void Report(string name, bool allow, MusicOverlapMode mode, bool boss, bool otherPlaying, float own, float nearest, string current)
    {
        string outcome = (allow ? "allowed " : "blocked ") + name;
        string inputs = "mode=" + mode + ", boss=" + boss + ", otherPoiPlaying=" + otherPlaying + ", own=" + own.ToString("0.#") + "m, nearestOther="
            + (float.IsInfinity(nearest) ? "<none>" : nearest.ToString("0.#") + "m") + ", playing=" + (string.IsNullOrEmpty(current) ? "<none>" : current);
        if (outcome != _lastOutcome)
        {
            _lastOutcome = outcome;
            ModLog.Info("PoiMusic: " + outcome + " - " + inputs);
        }
        else if (RuleLog.IsOn()) ModLog.Every("PoiMusic.Allow." + name, 5d, "PoiMusic: " + outcome + " (again) - " + inputs);
    }

    /// <summary>Tests: forgets which POI track was allowed last (a new test starts without the one before it).</summary>
    internal static bool ForgetTrack()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.ForgetTrack(): forgetting '{_poiTrack}'");
        _poiTrack = string.Empty;
        _poiTrackAt = -100f;
        { var cleared = _poiTrack.Length == 0; if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.ForgetTrack: returns {cleared}"); return cleared; }
    }

    /// <summary>Tests: forgets the volumes and the last outcome.</summary>
    internal static bool Reset()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Reset(): forgetting {Volumes.Count} volume(s)");
        Volumes.Clear();
        Caller = null;
        _lastOutcome = string.Empty;
        _poiTrack = string.Empty;
        _poiTrackAt = -100f;
        { var returnedAt109 = Volumes.Count == 0; if (RuleLog.IsOn()) ModLog.Verbose($"PoiMusic.Reset: returns {returnedAt109} (line 109)"); return returnedAt109; }
    }
}
