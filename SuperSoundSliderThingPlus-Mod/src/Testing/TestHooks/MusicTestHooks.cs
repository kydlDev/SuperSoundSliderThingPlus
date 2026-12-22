// MusicTestHooks.cs - DrakesTestLab hooks for the music extras (1.0.4): what plays, how long, and a song file ...

using System;
using System.IO;
using System.Text;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Infrastructure;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the music extras (1.0.4): what the game's music source plays, how long it has played
///     without a restart, and a short song file the test makes for itself. The settings are changed by the lab's own
///     setConfig step, so the tests go the way a player's change goes.
/// </summary>
internal static class MusicTestHooks
{
    private const string SongName = "ssst_lab_song.wav";
    private const int Rate = 22050;
    private const int BytesPerSample = 2;
    private const int HeaderBytes = 36;
    private const int BitsPerSample = 16;
    private const int FormatBytes = 16;
    private const float Tone = 440f;
    private const float Loudness = 0.5f;
    private const float FullTurn = Mathf.PI * 2f;

    private static string _steadyTrack;
    private static float _steadyAt;
    private static float _steadySince;

    /// <summary>What plays now, for example "playing=swamp location=swamp fading=0 external=False".</summary>
    [TestHook("SuperSoundSliderThingPlus.music.state")]
    private static string State()
    {
        MusicMan music = MusicMan.instance;
        AudioSource source = MusicFields.SourceOf(music);
        MusicMan.NamedMusic track = MusicFields.CurrentOf(music);
        string playing = track != null && source != null && source.isPlaying ? track.m_name : "none";
        string state = $"playing={playing} location={MusicFields.LocationOf(music) ?? "none"} " +
                       $"fading={MusicCrossfade.Fading} external={ExternalMusic.Playing}";
        ModLog.Every("MusicTestHooks.State", 1d, $"MusicTestHooks.State: returns {state}");
        return state;
    }

    /// <summary>
    ///     Has the track been heard for this many seconds without a stop or a jump back? The time counts from the first
    ///     call that saw it play (the game resumes a track where it stopped, so the position alone says nothing).
    ///     Expected outcome: true for a track that is not started again and again.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.music.steady")]
    private static bool Steady(string track, float seconds)
    {
        MusicMan music = MusicMan.instance;
        AudioSource source = MusicFields.SourceOf(music);
        MusicMan.NamedMusic current = MusicFields.CurrentOf(music);
        bool sounding = source != null && source.isPlaying && current != null && current.m_name == track;
        float at = sounding ? source.time : 0f;
        if (!sounding || track != _steadyTrack || at < _steadyAt)
        {
            _steadyTrack = sounding ? track : null;
            _steadySince = Time.unscaledTime;
        }

        _steadyAt = at;
        float heard = Time.unscaledTime - _steadySince;
        bool steady = sounding && heard >= seconds;
        ModLog.Every("MusicTestHooks.Steady", 1d,
            $"MusicTestHooks.Steady({track}, {seconds}): {steady} (heard {heard:0.0} s)");
        return steady;
    }

    /// <summary>
    ///     How loud the game's own music source is, in percent: 0 while the player's own song plays.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.music.gameVolume")]
    private static int GameVolume()
    {
        AudioSource source = MusicFields.SourceOf(MusicMan.instance);
        int percent = source == null ? 0 : Mathf.RoundToInt(source.volume * 100f);
        ModLog.Verbose($"MusicTestHooks.GameVolume: returns {percent}");
        return percent;
    }

    /// <summary>Writes a tone of the given length into the music folder. Returns the file name.</summary>
    [TestHook("SuperSoundSliderThingPlus.music.makeSong")]
    private static string MakeSong(int seconds)
    {
        Directory.CreateDirectory(ExternalMusic.MusicFolder);
        string path = Path.Combine(ExternalMusic.MusicFolder, SongName);
        int data = Rate * seconds * BytesPerSample;
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(HeaderBytes + data);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(FormatBytes);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(Rate);
            writer.Write(Rate * BytesPerSample);
            writer.Write((short)BytesPerSample);
            writer.Write((short)BitsPerSample);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(data);
            for (int i = 0; i < Rate * seconds; i++)
            {
                writer.Write((short)(Math.Sin(i * Tone * FullTurn / Rate) * short.MaxValue * Loudness));
            }
        }

        ModLog.Info($"MusicTestHooks: wrote the test song '{SongName}' ({seconds} s)");
        return SongName;
    }

    /// <summary>Removes the test song. Returns "removed" or "none".</summary>
    [TestHook("SuperSoundSliderThingPlus.music.removeSong")]
    private static string RemoveSong()
    {
        string path = Path.Combine(ExternalMusic.MusicFolder, SongName);
        bool there = File.Exists(path);
        if (there)
        {
            File.Delete(path);
        }

        string result = there ? "removed" : "none";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicTestHooks.RemoveSong: returns {result}");
        }

        return result;
    }
}
