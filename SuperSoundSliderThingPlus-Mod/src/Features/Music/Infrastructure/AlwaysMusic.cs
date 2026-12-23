// AlwaysMusic.cs - A track that plays all the time (1.0.4): the player picks one of the game's tracks ...

using System.Collections.Generic;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     A track that plays all the time (1.0.4). The player picks a track in [Music] Always Play Music; the game's
///     location music is set to it whenever it is not already: the game plays location music before sailing, the
///     weather or the biome, so the track wins over them. Requests of points of interest, and the game's requests to
///     stop the location music, are held back (<see cref="Holds" />). Boss and event music come before location music
///     in the game, so they are held back on their own (<see cref="HoldsEvent" />) unless the player ticked the box for
///     them. Runs every frame: the name is looked up only when the setting changes, and nothing is allocated.
/// </summary>
internal static class AlwaysMusic
{
    private const double LogSeconds = 2d;

    private static string _writtenFor = string.Empty;
    private static bool _listed;
    private static int _tracksSeen = -1;

    /// <summary>
    ///     The track that plays all the time right now (null = none: off, or the game has no such track).
    /// </summary>
    internal static string Resolved { get; private set; }

    /// <summary>Does the always-play track work: the music extras are on and a track is picked?</summary>
    private static bool Active
    {
        get
        {
            bool active = MusicSettings.AlwaysWritten.Length > 0 && MusicSettings.On;
            if (RuleLog.IsOn())
            {
                ModLog.Every("AlwaysMusic.Active", LogSeconds, $"AlwaysMusic.Active: returns {active}");
            }

            return active;
        }
    }

    /// <summary>
    ///     Called every frame after the game decided its music. Expected outcome: true when it asked the game to play
    ///     the always-play track now.
    /// </summary>
    internal static bool Tick(MusicMan music)
    {
        bool asked = false;
        if (Active)
        {
            asked = Player.m_localPlayer != null && Ask(music);
        }
        else
        {
            LetGo(music);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.Tick", LogSeconds, $"AlwaysMusic.Tick(music={music}): returns {asked}");
        }

        return asked;
    }

    /// <summary>
    ///     A request for the game's location music. Expected outcome: true = it is held back because it would replace
    ///     or stop the always-play track; false = it goes through (also while the always-play track is off).
    /// </summary>
    internal static bool Holds(MusicMan music, string requested)
    {
        bool holds = Resolved != null && MusicOverlapRules.HoldsLocation(Resolved, MusicFields.LocationOf(music),
            requested, MusicSettings.BossOver);
        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.Holds", LogSeconds,
                $"AlwaysMusic.Holds(requested={requested}): returns {holds} (always={Resolved})");
        }

        return holds;
    }

    /// <summary>
    ///     Asked before the game handles event music (raids and boss fights). Expected outcome: true = an event track
    ///     would play over the always-play track and the player did not allow it: the game skips it.
    /// </summary>
    internal static bool HoldsEvent(MusicMan music)
    {
        string track = Resolved == null ? null : MusicFields.EventTrack();
        bool holds = track != null &&
                     !MusicOverlapRules.MayPlayOverAlways(track, MusicSettings.BossOver, MusicSettings.EventOver);
        if (holds)
        {
            MusicFields.ForgetEvent(music);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.HoldsEvent", LogSeconds, $"AlwaysMusic.HoldsEvent(track={track}): returns " +
                                                               $"{holds}");
        }

        return holds;
    }

    /// <summary>
    ///     Expected outcome: true while the always-play track is the game's location music (it then plays at its full
    ///     volume, also at the edge of a place whose music fades with the distance).
    /// </summary>
    internal static bool Owns(MusicMan music)
    {
        bool owns = Resolved != null && MusicFields.LocationOf(music) == Resolved;
        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.Owns", LogSeconds, $"AlwaysMusic.Owns(music={music}): returns {owns}");
        }

        return owns;
    }

    private static bool Ask(MusicMan music)
    {
        string name = NameFor(music);
        string location = MusicFields.LocationOf(music);
        bool boss = MusicSettings.BossOver && MusicOverlapRules.IsBossTrack(location);
        bool ask = name != null && location != name && !boss;
        if (ask)
        {
            MusicFields.SetLocation(music, name);

            if (RuleLog.IsOn())
            {
                ModLog.Every("AlwaysMusic.Ask", LogSeconds,
                    $"AlwaysMusic: the game is asked to play '{name}' (picked: '{MusicSettings.AlwaysWritten}')");
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.Ask:return", LogSeconds, $"AlwaysMusic.Ask(music={music}): returns {ask} " +
                                                               $"({name})");
        }

        return ask;
    }

    /// <summary>The setting was emptied or switched off: the game chooses its music again.</summary>
    private static void LetGo(MusicMan music)
    {
        if (Resolved != null)
        {
            if (Owns(music))
            {
                MusicFields.SetLocation(music, null);
            }

            ModLog.Info($"AlwaysMusic: '{Resolved}' no longer plays all the time, the game chooses its music");
            Resolved = null;
            _writtenFor = string.Empty;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.LetGo", LogSeconds, $"AlwaysMusic.LetGo(music={music}): track {Resolved}");
        }
    }

    /// <summary>
    ///     Expected outcome: the game's track name for what the player picked (null = the game has no such track). The
    ///     game's list is read only when the setting changed, or while nothing was found and the list grew.
    /// </summary>
    private static string NameFor(MusicMan music)
    {
        string written = MusicSettings.AlwaysWritten;
        int tracks = music.m_music.Count;
        if (written != _writtenFor || (Resolved == null && tracks != _tracksSeen))
        {
            List<string> names = MusicFields.TrackNames(music);
            if (!_listed)
            {
                _listed = true;
                ModLog.Info("Music tracks of the game: " + string.Join(", ", names.ToArray()));
            }

            _writtenFor = written;
            _tracksSeen = tracks;
            Resolved = MusicNameRules.InGame(MusicNameRules.TrackFor(written), names);
            ModLog.Info($"AlwaysMusic: '{written}' picks the track '{Resolved ?? "none (no track fits)"}'");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AlwaysMusic.NameFor", LogSeconds, $"AlwaysMusic.NameFor(music={music}): returns {Resolved}");
        }

        return Resolved;
    }
}
