// LargeSongTestHooks.cs - TEST ONLY: how long does the game wait when a long song has been loaded?

using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Features.Music.Infrastructure;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets tests with large amounts). Writes an mp3 of many minutes (empty
///     frames: silence, but the decoder has its full work) and loads it unpacked and compressed. Tells the longest
///     frame of both, because the waiting can be inside the loader as well as in our own call.
/// </summary>
internal static class LargeSongTestHooks
{
    private const string FileName = "ssst_lab_long.mp3";
    private const int FrameBytes = 417;
    private const int FramesPerMinute = 2297;
    private const int CalmFrames = 20;
    private const float MillisecondsPerSecond = 1000f;
    private static readonly byte[] FrameHeader = { 0xFF, 0xFB, 0x90, 0x00 }; // MPEG 1 layer 3, 128 kbit/s, 44.1 kHz
    private static string _result = string.Empty;
    private static string _part = string.Empty;

    /// Starts the test with a song of this many minutes. Expected outcome: "started".
    [TestHook("SuperSoundSliderThingPlus.song.start")]
    private static string Begin(int minutes)
    {
        Player player = Player.m_localPlayer;
        string text = "Failed: no player";
        if (player != null)
        {
            _result = string.Empty;
            player.StartCoroutine(Run(minutes));
            text = "started";
        }

        ModLog.Info("LargeSong: " + text);
        return text;
    }

    /// Is the test over?
    [TestHook("SuperSoundSliderThingPlus.song.done")]
    private static bool Done()
    {
        bool done = _result.Length > 0;
        ModLog.Verbose($"LargeSong.Done: returns {done}");
        return done;
    }

    /// The longest frame while loading, unpacked and compressed.
    [TestHook("SuperSoundSliderThingPlus.song.result")]
    private static string Result()
    {
        ModLog.Info("LargeSong result: " + _result);
        return _result;
    }

    private static IEnumerator Run(int minutes)
    {
        Directory.CreateDirectory(ExternalMusic.MusicFolder);
        string path = Path.Combine(ExternalMusic.MusicFolder, FileName);
        WriteSong(path, minutes * FramesPerMinute);
        yield return Load(path, false);
        string unpacked = _part;
        yield return Load(path, true);
        string compressed = _part;
        File.Delete(path);
        _result = $"mp3 of {minutes} min; unpacked: {unpacked}; compressed: {compressed}";
        ModLog.Info("LargeSong: over, " + _result);
    }

    private static IEnumerator Load(string path, bool compressed)
    {
        yield return Rest();
        float longest = 0f;
        using (UnityWebRequest request = ExternalMusic.RequestOf(path, compressed))
        {
            request.SendWebRequest();
            while (!request.isDone)
            {
                yield return null;
                longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            }

            var watch = Stopwatch.StartNew();
            AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
            double call = watch.Elapsed.TotalMilliseconds;
            float seconds = clip == null ? 0f : clip.length;
            for (int i = 0; i < CalmFrames; i++)
            {
                yield return null;
                longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            }

            Object.Destroy(clip);
            _part = string.Format(CultureInfo.InvariantCulture,
                "{0:0} s of music, longest frame {1:0.0} ms, call {2:0.0} ms",
                seconds, longest * MillisecondsPerSecond, call);
        }

        ModLog.Info($"LargeSong.Load(compressed={compressed}): {_part}");
    }

    /// A few calm frames, so the work before is not counted.
    private static IEnumerator Rest()
    {
        ModLog.Verbose($"LargeSong.Rest: {CalmFrames} frames");
        for (int i = 0; i < CalmFrames; i++)
        {
            yield return null;
        }
    }

    private static void WriteSong(string path, int frames)
    {
        byte[] frame = new byte[FrameBytes];
        FrameHeader.CopyTo(frame, 0);
        using (FileStream file = File.Create(path))
        {
            for (int i = 0; i < frames; i++)
            {
                file.Write(frame, 0, frame.Length);
            }
        }

        ModLog.Verbose($"LargeSong.WriteSong: {frames} frames");
    }
}
