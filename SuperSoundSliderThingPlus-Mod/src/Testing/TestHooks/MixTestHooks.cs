// MixTestHooks.cs - TEST ONLY: measures the FINAL MIX. A steady sine tone is played through one mixer ...

using System;
using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     TEST ONLY: measures the FINAL MIX. A steady sine tone is played through one mixer group and the listener's
///     output block (AudioListener.GetOutputData = what leaves the master mixer) is measured while the game's master
///     volume changes, so the master's real effect on the audio that reaches the speakers is seen, not only the
///     routing. The tone is loud for a fraction of a second at the test profile's level.
/// </summary>
internal static class MixTestHooks
{
    private const int StereoChannels = 2;
    private const double Epsilon0p005 = 0.005;
    private const int ShownDigits = 5;

    private const int BlockSize = 1024;
    private const int SampleRate = 44100;
    private static long _phase;
    private static GameObject _tone;
    private static double _marked = double.NaN;
    private static readonly float[] Left = new float[BlockSize];
    private static readonly float[] Right = new float[BlockSize];

    /// <summary>
    ///     Starts a looping sine tone through the named mixer group ("SFX", "SFX_LARGE", "Ambient", "GUI", or "none"
    ///     for no group). Returns what it did.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mix.tone")]
    private static string Tone(string group)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MixTestHooks.Tone(group={group})");
        }

        Stop();
        AudioMixerGroup target = null;
        if (group != "none")
        {
            if (AudioMan.instance == null || AudioMan.instance.m_masterMixer == null)
            {
                return "Failed: no AudioMan";
            }

            foreach (AudioMixerGroup g in AudioMan.instance.m_masterMixer.FindMatchingGroups(group))
            {
                if (g.name == group)
                {
                    target = g;
                }
            }

            if (target == null)
            {
                return "Failed: no mixer group '" + group + "'";
            }
        }

        AudioClip.PCMReaderCallback fill = buffer =>
        {
            for (int i = 0; i < buffer.Length; i++)
            {
                buffer[i] = 0.6f * Mathf.Sin(2f * Mathf.PI * 440f * (_phase % SampleRate) / SampleRate);
                _phase++;
            }
        };
        var clip = AudioClip.Create("ssst_tone", SampleRate, 1, SampleRate, true, fill);
        _tone = new GameObject("SSST_Tone");
        AudioSource source = _tone.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 1f;
        source.outputAudioMixerGroup = target;
        source.ignoreListenerPause = true;
        // everything else the game plays (9 effects, music, ambient measured in the failing runs) would be added to the
        // measured block and scaled differently; only the tone is measured
        AudioListener.pause = true;
        source.Play();
        return "tone through " + (target != null ? target.name : "no group");
    }

    /// <summary>The final output level (RMS of the listener's output block, both channels) right now.</summary>
    [TestHook("SuperSoundSliderThingPlus.mix.level")]
    private static double Level()
    {
        double levelResult = Math.Round(Measure(), 5);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MixTestHooks.Level: returns {levelResult}");
        }

        return levelResult;
    }

    /// <summary>Remembers the current final output level as the reference.</summary>
    [TestHook("SuperSoundSliderThingPlus.mix.mark")]
    private static double Mark()
    {
        _marked = Measure();
        ModLog.Info("SoundTestHooks: MIX mark " + _marked.ToString("F5", CultureInfo.InvariantCulture));
        return Math.Round(_marked, ShownDigits);
    }

    /// <summary>
    ///     Is the final output now `expected` x the marked level (within `tolerance`)? The reference must be audible (a
    ///     silent reference proves nothing).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mix.ratioNear")]
    private static bool RatioNear(double expected, double tolerance)
    {
        double now = Measure();
        if (double.IsNaN(_marked) || _marked < Epsilon0p005)
        {
            ModLog.Info("SoundTestHooks: MIX reference too quiet to judge (" +
                        _marked.ToString("F5", CultureInfo.InvariantCulture) + ")");
            return false;
        }

        double ratio = now / _marked;
        bool ok = Math.Abs(ratio - expected) <= tolerance;
        ModLog.Info("SoundTestHooks: MIX marked " + _marked.ToString("F5", CultureInfo.InvariantCulture) + " now " +
                    now.ToString("F5", CultureInfo.InvariantCulture) + " ratio " +
                    ratio.ToString("F3", CultureInfo.InvariantCulture) + " expected " +
                    expected.ToString("F3", CultureInfo.InvariantCulture) + " -> " + (ok ? "ok" : "WRONG") +
                    " | " + Describe());
        return ok;
    }

    /// <summary>
    ///     The game's master volume, as the mixer applies it to the effects (amplitude factor = sqrt of the linear
    ///     volume: the game converts it with 10 x log10).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mix.stop")]
    private static bool Stop()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("MixTestHooks.Stop: called");
        }

        AudioListener.pause = false;
        if (_tone != null)
        {
            Object.Destroy(_tone);
        }

        _tone = null;
        _marked = double.NaN;
        return _tone == null;
    }

    /// <summary>
    ///     Diagnostics for a wrong reading: the mixer's own SfxVol/GuiVol (dB), the game's master, the tone's group,
    ///     and what else is audible (other playing sources by mixer group).
    /// </summary>
    private static string Describe()
    {
        AudioMixer mixer = AudioMan.instance != null ? AudioMan.instance.m_masterMixer : null;
        float sfx = float.NaN;
        float gui = float.NaN;
        if (mixer != null)
        {
            mixer.GetFloat("SfxVol", out sfx);
            mixer.GetFloat("GuiVol", out gui);
        }

        string description = "tone group " + ToneGroup() + ", mixer SfxVol " +
                             sfx.ToString("F2", CultureInfo.InvariantCulture) + " dB, GuiVol " +
                             gui.ToString("F2", CultureInfo.InvariantCulture) + " dB, game sfx volume " +
                             AudioMan.GetSFXVolume().ToString("F3", CultureInfo.InvariantCulture) + ", dt " +
                             Time.deltaTime.ToString("F3", CultureInfo.InvariantCulture) + ", other playing: " +
                             OthersPlaying();
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MixTestHooks.Describe: returns {description}");
        }

        return description;
    }

    /// <summary>The mixer group of the test tone ("none" without a tone or a group).</summary>
    private static string ToneGroup()
    {
        AudioSource source = _tone != null ? _tone.GetComponent<AudioSource>() : null;
        bool grouped = source != null && source.outputAudioMixerGroup != null;
        string group = grouped ? source.outputAudioMixerGroup.name : "none";
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MixTestHooks.ToneGroup: returns {group}");
        }

        return group;
    }

    /// <summary>The other playing audio sources by mixer group, e.g. "Sfx=3, Gui=1" ("none" when quiet).</summary>
    private static string OthersPlaying()
    {
        var others = new Dictionary<string, int>();
        foreach (AudioSource src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            Tally(others, src);
        }

        var parts = new List<string>();
        foreach (KeyValuePair<string, int> kv in others)
        {
            parts.Add(kv.Key + "=" + kv.Value);
        }

        string text = parts.Count == 0 ? "none" : string.Join(", ", parts.ToArray());
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MixTestHooks.OthersPlaying: returns {text}");
        }

        return text;
    }

    /// <summary>Counts a playing source (not the test tone) under its mixer group.</summary>
    private static void Tally(Dictionary<string, int> others, AudioSource src)
    {
        bool other = src != null && src.isPlaying && src.gameObject != _tone;
        if (other)
        {
            string g = src.outputAudioMixerGroup != null ? src.outputAudioMixerGroup.name : "none";
            others[g] = others.ContainsKey(g) ? others[g] + 1 : 1;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MixTestHooks.Tally: counted={other}");
        }
    }

    private static double Measure()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("MixTestHooks.Measure: called");
        }

        AudioListener.GetOutputData(Left, 0);
        AudioListener.GetOutputData(Right, 1);
        double sum = 0;
        for (int i = 0; i < BlockSize; i++)
        {
            sum += Left[i] * Left[i] + Right[i] * Right[i];
        }

        return Math.Sqrt(sum / (StereoChannels * BlockSize));
    }
}
