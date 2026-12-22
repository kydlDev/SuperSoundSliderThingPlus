// AlwaysMusic.cs - A track that plays all the time (1.1.0): the player writes the name of a game track ...

using System.Collections.Generic;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     A track that plays all the time (1.1.0). The player writes the name of a game track, or a word of it, in [Music]
///     Always Play Music. Twice a second the game's location music is set to that track whenever it is not already: the
///     game plays location music before sailing, the weather or the biome, so the track wins over them. It also wins
///     over boss and event music unless the boxes Boss / Event Music Plays Over Always Music are ticked (both off by
///     default). The other points of interest are held back by <see cref="Holds" /> so they do not change the track.
///     The name is matched against the game's own list of tracks (<see cref="MusicNameRules" />); that list is written
///     to the log once.
/// </summary>
internal static class AlwaysMusic
{
    private const float CheckEvery = 0.5f;
    private const double Number2 = 2d;

    private static string _writtenFor = string.Empty;
    private static float _nextCheck;
    private static bool _listed;
    private static int _namesSeen = -1;

    /// <summary>
    ///     The track that plays all the time right now (null = none: off, or no track fits what was written).
    /// </summary>
    internal static string Resolved { get; private set; }

    /// <summary>Does the always-play track work: the music extras are on and something is written?</summary>
    internal static bool Active
    {
        get
        {
            bool active = MusicSettings.On && !string.IsNullOrWhiteSpace(MusicSettings.AlwaysWritten);
            if (RuleLog.IsOn())
            {
                ModLog.Every("AlwaysMusic.Active", Number2, $"AlwaysMusic.Active: returns {active}");
            }

            return active;
        }
    }

    /// <summary>
    ///     Called after the game decided its music for the frame. Expected outcome: true when it asked the game to play
    ///     the always-play track now.
    /// </summary>
    internal static bool Tick(MusicMan music)
    {
        bool asked = false;
        if (Active && music != null && Player.m_localPlayer != null && Time.unscaledTime >= _nextCheck)
        {
            _nextCheck = Time.unscaledTime + CheckEvery;
            asked = Assert(music);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.Tick", Number2, $"AlwaysMusic.Tick(music={music}): returns {asked}");
        }

        return asked;
    }

    /// <summary>
    ///     Expected outcome: false = the request for this location track goes through (the always-play track itself, a
    ///     boss track, a request to stop, or the always-play track is off); true = it is held back.
    /// </summary>
    internal static bool Holds(string requested)
    {
        bool holds = Active && Resolved != null && IsOtherTrack(requested);
        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.Holds", Number2,
                $"AlwaysMusic.Holds(requested={requested}): returns {holds} (always={Resolved})");
        }

        return holds;
    }

    /// <summary>Expected outcome: true for a track other than the always-play one that may not take over.</summary>
    private static bool IsOtherTrack(string requested)
    {
        bool other = !string.IsNullOrEmpty(requested) && requested != Resolved;
        bool bossAllowed = MusicSettings.BossOver && MusicOverlapRules.IsBossTrack(requested);
        bool holds = other && !bossAllowed;
        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.IsOtherTrack", Number2,
                $"AlwaysMusic.IsOtherTrack(requested={requested}): returns {holds}");
        }

        return holds;
    }

    private static bool Assert(MusicMan music)
    {
        string name = NameFor(music);
        bool ask = name != null && !ExternalMusic.Playing && !YieldsTo(music) &&
                   MusicFields.LocationOf(music) != name;
        if (ask)
        {
            music.LocationMusic(name);
            ModLog.Every("AlwaysMusic.Ask", Number2 * Number2 * Number2,
                $"AlwaysMusic: the game is asked to play '{name}' (written: '{MusicSettings.AlwaysWritten}')");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AlwaysMusic.Assert(music={music}): returns {ask} (name={name})");
        }

        return ask;
    }

    /// <summary>
    ///     Expected outcome: true when boss or event music may play over the always-play track right now (the matching
    ///     box is ticked). An event track the player did not allow is forgotten so the game does not start it.
    /// </summary>
    private static bool YieldsTo(MusicMan music)
    {
        if (!MusicSettings.EventOver)
        {
            MusicFields.ClearEvent(music);
        }

        bool yields = (MusicSettings.BossOver && MusicFields.BossPlaying(music)) ||
                      (MusicSettings.EventOver && MusicFields.EventActive(music));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AlwaysMusic.YieldsTo(music={music}): returns {yields}");
        }

        return yields;
    }

    /// <summary>Expected outcome: the game's track name for what the player wrote (null = none fits).</summary>
    private static string NameFor(MusicMan music)
    {
        string written = MusicSettings.AlwaysWritten;
        List<string> names = MusicFields.TrackNames(music);
        if (!_listed && names.Count > 0)
        {
            _listed = true;
            ModLog.Info("Music tracks of the game: " + string.Join(", ", names.ToArray()));
        }

        if (written != _writtenFor || (Resolved == null && names.Count != _namesSeen))
        {
            _writtenFor = written;
            _namesSeen = names.Count;
            Resolved = MusicNameRules.InGame(MusicNameRules.TrackFor(written), names);
            ModLog.Info($"AlwaysMusic: '{written}' picks the track '{Resolved ?? "none (no track fits)"}'");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AlwaysMusic.NameFor(music={music}): returns {Resolved}");
        }

        return Resolved;
    }
}
