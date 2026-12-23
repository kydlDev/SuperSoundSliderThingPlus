// ExternalMusic.cs - The player's own music file instead of the game's music (1.0.4): loads the file once, ...

using System;
using System.IO;
using BepInEx;
using KydlCore.Common;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Integrations.Valheim;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     The player's own music file instead of the game's music (1.0.4). [Music] External Music File names a .wav, .ogg
///     or .mp3. The file is read with the game's audio loader (a web request on a file address, polled each frame, so
///     the game never waits for it), measured for its loudness and played on repeat on an audio source of its own that
///     uses the game's music mixer. An .ogg or .mp3 stays compressed in memory: unpacking a whole song at once makes
///     the game wait and takes about 10 MB per minute. While it plays the game's own music source is kept silent. A
///     change of the setting loads the new file; an empty setting (or a file that cannot be read) gives the music back
///     to the game. The measuring and the gain are the same rules the sound equalizer uses.
/// </summary>
internal static class ExternalMusic
{
    private const double LogSeconds = 2d;
    private const long BytesPerMegabyte = 1024L * 1024L;
    private const float MinObservedVolume = 0.01f;

    private static string _path;
    private static string _writtenFor = string.Empty;
    private static AudioClip _clip;
    private static UnityWebRequest _request;
    private static AudioSource _source;
    private static float _gain = 1f;

    /// <summary>True while the player's file plays (the game's music is silent then).</summary>
    internal static bool Playing => _source != null && _source.isPlaying;

    /// <summary>The folder a bare file name is looked for in: BepInEx\config\SuperSoundSliderThingPlus\Music.</summary>
    internal static string MusicFolder => Path.Combine(Paths.ConfigPath, "SuperSoundSliderThingPlus", "Music");

    /// <summary>
    ///     Called every frame after the game's music update. Expected outcome: true while the player's file plays.
    /// </summary>
    internal static bool Tick(MusicMan music)
    {
        string written = MusicSettings.FileWritten;
        if (written.Length > 0 && !MusicSettings.On)
        {
            written = string.Empty;
        }

        if (written != _writtenFor)
        {
            Change(written);
        }

        Poll(music);
        bool playing = Playing;
        if (playing)
        {
            Silence(music);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ExternalMusic.Tick", LogSeconds, $"ExternalMusic.Tick(music={music}): returns {playing}");
        }

        return playing;
    }

    /// <summary>
    ///     The setting changed: the old song stops and the new file is loaded. The path is worked out only here, so a
    ///     frame without a change costs one comparison.
    /// </summary>
    private static void Change(string written)
    {
        _writtenFor = written;
        Release();
        string wanted = ExternalMusicRules.ResolvePath(written, MusicFolder);
        bool started = wanted != null && Begin(wanted);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.Change(written={written}): loading={started}");
        }
    }

    /// <summary>Starts loading a file. Expected outcome: true when a request was started.</summary>
    private static bool Begin(string path)
    {
        string problem = Check(path);
        bool started = problem == null;
        if (started)
        {
            _path = path;
            _request = RequestOf(path, TypeOf(path) != AudioType.WAV);
            _request.SendWebRequest();
            ModLog.Info($"ExternalMusic: loading '{path}'");
        }
        else
        {
            ModLog.Warn($"ExternalMusic: '{path}' is not played: {problem}");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.Begin(path={path}): returns {started} (problem={problem})");
        }

        return started;
    }

    /// <summary>
    ///     A request for a song, not sent yet. Compressed: the song is unpacked bit by bit while it plays.
    /// </summary>
    internal static UnityWebRequest RequestOf(string path, bool compressed)
    {
        UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path), TypeOf(path));
        var handler = (DownloadHandlerAudioClip)request.downloadHandler;
        handler.streamAudio = false;
        handler.compressed = compressed;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.RequestOf(path={path}, compressed={compressed}): returns {request.url}");
        }

        return request;
    }

    /// <summary>Expected outcome: why the file cannot be played, or null when it can.</summary>
    private static string Check(string path)
    {
        string problem = ProblemOf(path);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.Check(path={path}): returns {problem ?? "ok"}");
        }

        return problem;
    }

    /// <summary>Expected outcome: why the file cannot be played, or null when it can.</summary>
    private static string ProblemOf(string path)
    {
        string problem = null;
        if (!ExternalMusicRules.IsSupported(path))
        {
            problem = "only .wav, .ogg and .mp3 files are supported";
        }

        if (problem == null && !File.Exists(path))
        {
            problem = "the file does not exist (a bare name is looked for in " + MusicFolder + ")";
        }

        if (problem == null && new FileInfo(path).Length > ExternalMusicRules.MaxBytes)
        {
            problem = "the file is bigger than " + ExternalMusicRules.MaxBytes / BytesPerMegabyte + " MB";
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.ProblemOf(path={path}): returns {problem ?? "none"}");
        }

        return problem;
    }

    private static AudioType TypeOf(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        AudioType type;
        switch (extension)
        {
            case ".ogg":
                type = AudioType.OGGVORBIS;
                break;
            case ".mp3":
                type = AudioType.MPEG;
                break;
            default:
                type = AudioType.WAV;
                break;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.TypeOf(path={path}): returns {type}");
        }

        return type;
    }

    /// <summary>Checks a running load; starts the song when it is done. Expected outcome: true once it plays.</summary>
    private static bool Poll(MusicMan music)
    {
        bool playing = false;
        if (_request != null && _request.isDone)
        {
            UnityWebRequest done = _request;
            _request = null;
            playing = done.result == UnityWebRequest.Result.Success && Start(music, done);
            if (!playing)
            {
                ModLog.Warn($"ExternalMusic: '{_path}' could not be loaded ({done.error}); the game's music plays");
                _path = null;
            }

            done.Dispose();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ExternalMusic.Poll", LogSeconds, $"ExternalMusic.Poll(music={music}): returns {playing}");
        }

        return playing;
    }

    private static bool Start(MusicMan music, UnityWebRequest done)
    {
        AudioClip clip = DownloadHandlerAudioClip.GetContent(done);
        bool ok = clip != null && clip.samples > 0 && music != null;
        if (ok)
        {
            clip.name = Path.GetFileName(_path);
            _clip = clip;
            _gain = 1f;
            var go = new GameObject("SuperSoundSliderThingPlus_ExternalMusic");
            Object.DontDestroyOnLoad(go); // the song goes on from the main menu into the world
            _source = go.AddComponent<AudioSource>();
            _source.clip = clip;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.outputAudioMixerGroup = music.m_musicMixer;
            _source.volume = _gain * MusicMan.m_masterMusicVolume;
            _source.Play();
            ModLog.Info($"ExternalMusic: '{clip.name}' plays ({clip.length:F0} s, loudness gain {_gain:F2})");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.Start(music={music}): returns {ok}");
        }

        return ok;
    }

    /// <summary>
    ///     Expected outcome: the factor that brings the song's loudness to the target of the sound equalizer; 1 while
    ///     it is not known yet. The samples of a loaded song cannot be read reliably, so the level is learned from the
    ///     source's output while it plays (<see cref="ClipMeter" />), like for the game's own sounds.
    /// </summary>
    private static float GainOf(AudioSource source)
    {
        float gain = _gain;
        if (MusicSettings.EqualizeFile)
        {
            ClipMeter.Observe(source, Mathf.Max(source.volume, MinObservedVolume));
            float rms = ClipMeter.RmsOf(source.clip);
            if (rms > 0f)
            {
                OperationResponse<float> result = LoudnessRules.Gain(rms, ModSettings.TargetRms.Value,
                    ModSettings.MinGain.Value, ModSettings.MaxGain.Value);
                gain = result.IsSuccess ? result.Value : 1f;
            }
        }
        else
        {
            gain = 1f;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ExternalMusic.GainOf", LogSeconds, $"ExternalMusic.GainOf(source={source}): returns {gain}");
        }

        return gain;
    }

    /// <summary>Keeps the game's own music source silent and follows the music volume of the game.</summary>
    private static void Silence(MusicMan music)
    {
        AudioSource game = MusicFields.SourceOf(music);
        if (game != null)
        {
            game.volume = 0f;
        }

        _gain = GainOf(_source);
        _source.volume = _gain * MusicMan.m_masterMusicVolume;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ExternalMusic.Silence", LogSeconds, $"ExternalMusic.Silence(music={music}): gain {_gain}");
        }
    }

    /// <summary>Stops the playing song and frees it.</summary>
    private static void StopSource()
    {
        if (_source != null)
        {
            _source.Stop();
            Object.Destroy(_source.gameObject);
        }

        if (_clip != null)
        {
            ModLog.Info($"ExternalMusic: the song '{_clip.name}' is stopped, the game's music plays");
            Object.Destroy(_clip); // a .wav takes about 10 MB per minute
        }

        _source = null;
        _clip = null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.StopSource: the song is gone ({_source == null})");
        }
    }

    /// <summary>Stops the song (or its loading) and gives the music back to the game.</summary>
    private static void Release()
    {
        if (_request != null)
        {
            _request.Dispose();
            _request = null;
        }

        StopSource();
        _path = null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExternalMusic.Release: the song is released (written: '{_writtenFor}')");
        }
    }
}
