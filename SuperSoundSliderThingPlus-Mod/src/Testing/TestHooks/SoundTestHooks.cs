// SoundTestHooks.cs - DrakesTestLab hooks for the sound feature (same rules as ModTestHooks: real code ...

using System;
using System.Globalization;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Bootstrap;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using SuperSoundSliderThingPlus.Integrations.Harmony;
using SuperSoundSliderThingPlus.Integrations.Valheim;
using SuperSoundSliderThingPlus.Presentation.Hub.Commands;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the sound feature (same rules as ModTestHooks: real code paths, short stable answers;
///     `min` / `max` are NOT available on a hook step, so numbers a test must bound are exposed as bool reads like
///     ProbeAudible / ProbeSilent). The probe is ONE sound the test plays itself (an effect prefab found among the
///     loaded assets), so a test never depends on what the world happens to play.
/// </summary>
internal static class SoundTestHooks
{
    private const float Epsilon0p0005 = 0.0005f;
    private const int ShownDigits = 4;
    private const float ProbeHeight = 0.5f;
    private const float CubDistance = 4f;

    private const float AudibleAbove = 0.001f;
    private const float SilentBelow = 0.0001f;
    private static GameObject _probe;
    private static AudioSource _probeSource;

    private static GameObject _cub;
    private static float _baseline = float.NaN;

    /// <summary>
    ///     The hub slider's path (dispatcher -> handler -> rules -> executor). Returns the response, e.g. "Success:
    ///     clamped into range".
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mute.set")]
    private static string MuteSet(string slider, double value)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundTestHooks.MuteSet(slider={slider}, value={value})");
        }

        if (ModInstaller.Current == null)
        {
            return "Failed: mod not installed";
        }

        SoundSlider parsed;
        if (!TryParse(slider, out parsed))
        {
            return "Failed: unknown slider '" + slider + "'";
        }

        return SoundCommands.SetMute(ModInstaller.Current.Deps.Commands, parsed, (float)value).ToString();
    }

    /// <summary>The stored mute level (percent) of a slider; NaN for an unknown slider.</summary>
    [TestHook("SuperSoundSliderThingPlus.mute.value")]
    private static double MuteValue(string slider)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundTestHooks.MuteValue(slider={slider})");
        }

        SoundSlider parsed;
        return TryParse(slider, out parsed) ? SoundLevels.MuteOf(parsed) : double.NaN;
    }

    /// <summary>
    ///     The live loudness factor of a category (D-011: (1 - master) x (1 - category)); NaN for an unknown category.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.sound.factor")]
    private static double Factor(string category)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundTestHooks.Factor(category={category})");
        }

        SoundCategory parsed;
        return Enum.TryParse(category, true, out parsed) ? SoundLevels.Factor(parsed) : double.NaN;
    }

    /// <summary>
    ///     Has the patch classified a sound whose name contains `sound` into `category` (the recorder saw it)?
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.sound.classified")]
    private static bool Classified(string sound, string category)
    {
        SoundCategory parsed;
        bool known = Enum.TryParse(category, true, out parsed);
        bool seen = known && SoundRecorder.Has(sound, parsed);
        ModLog.Verbose("SoundTestHooks: classified '" + sound + "' as " + category + " -> " + seen + " (recorded: " +
                       SoundRecorder.Summary() + ")");
        return seen;
    }

    /// <summary>
    ///     Plays one effect prefab next to the player and keeps it as THE probe. Returns what happened, e.g. "playing
    ///     sfx_thunder(Clone)".
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.sound.play")]
    private static string Play(string prefab)
    {
        Clear();
        GameObject source = FindPrefab(prefab);
        if (source == null)
        {
            return "Failed: no loaded prefab named '" + prefab + "'";
        }

        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "Failed: no local player";
        }

        _probe = Object.Instantiate(source, player.transform.position + Vector3.up, Quaternion.identity);
        _probeSource = _probe.GetComponentInChildren<AudioSource>();
        StartIfIdle(_probe);
        ModLog.Verbose("SoundTestHooks: playing " + _probe.name + ", audio source " + (_probeSource != null));
        return _probeSource != null ? "playing " + _probe.name : "Failed: '" + prefab + "' has no AudioSource";
    }

    /// <summary>
    ///     Spawns a wolf cub and plays the effect prefab at the cub (the sound of a wolf PUP), keeping it as THE probe.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.sound.playAtCub")]
    private static string PlayAtCub(string prefab)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundTestHooks.PlayAtCub(prefab={prefab})");
        }

        Clear();
        GameObject cubPrefab = FindNetPrefab("Wolf_cub");
        GameObject source = FindPrefab(prefab);
        Player player = Player.m_localPlayer;
        if (cubPrefab == null || source == null || player == null)
        {
            return "Failed: cub " + (cubPrefab != null) + " sound " + (source != null) + " player " + (player != null);
        }

        _cub = Object.Instantiate(cubPrefab, player.transform.position + player.transform.forward * CubDistance,
            Quaternion.identity);
        _probe = Object.Instantiate(source, _cub.transform.position + Vector3.up * ProbeHeight, Quaternion.identity);
        _probeSource = _probe.GetComponentInChildren<AudioSource>();
        StartIfIdle(_probe);
        return _probeSource != null
            ? "playing " + _probe.name + " at a cub"
            : "Failed: '" + prefab + "' has no AudioSource";
    }

    /// <summary>Remembers the probe's volume right now as the reference for <see cref="ProbeRatioNear" />.</summary>
    [TestHook("SuperSoundSliderThingPlus.probe.mark")]
    private static double ProbeMark()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("SoundTestHooks.ProbeMark: called");
        }

        _baseline = Alive() ? _probeSource.volume : float.NaN;
        return Math.Round(_baseline, ShownDigits);
    }

    /// <summary>Is the probe's volume now `expected` x the marked volume (within `tolerance`)?</summary>
    [TestHook("SuperSoundSliderThingPlus.probe.ratioNear")]
    private static bool ProbeRatioNear(double expected, double tolerance)
    {
        if (!Alive() || float.IsNaN(_baseline) || _baseline <= Epsilon0p0005)
        {
            return false;
        }

        double ratio = _probeSource.volume / _baseline;
        bool near = Math.Abs(ratio - expected) <= tolerance;
        ModLog.Info("SoundTestHooks: AUDIT " + _probeSource.gameObject.name + " baseline " +
                    _baseline.ToString("F4", CultureInfo.InvariantCulture) +
                    " now " + _probeSource.volume.ToString("F4", CultureInfo.InvariantCulture) + " ratio " +
                    ratio.ToString("F3", CultureInfo.InvariantCulture) + " expected " +
                    expected + " -> " + (near ? "ok" : "WRONG"));
        return near;
    }

    /// <summary>Is the probe sound playing right now?</summary>
    [TestHook("SuperSoundSliderThingPlus.sound.probePlaying")]
    private static bool ProbePlaying()
    {
        bool probePlayingResult = Alive() && _probeSource.isPlaying;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundTestHooks.ProbePlaying: returns {probePlayingResult}");
        }

        return probePlayingResult;
    }

    /// <summary>
    ///     Is the probe playing AND audible (the volume the game and the patches left on its AudioSource)?
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.sound.probeAudible")]
    private static bool ProbeAudible()
    {
        bool audible = Alive() && _probeSource.isPlaying && _probeSource.volume > AudibleAbove;
        ModLog.Verbose("SoundTestHooks: probeAudible " + audible + " (" + Describe() + ")");
        return audible;
    }

    /// <summary>
    ///     Is the probe playing but silenced (volume at zero)? A sound that is not playing is NOT silent here: the test
    ///     must prove it plays.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.sound.probeSilent")]
    private static bool ProbeSilent()
    {
        bool silent = Alive() && _probeSource.isPlaying && _probeSource.volume < SilentBelow;
        ModLog.Verbose("SoundTestHooks: probeSilent " + silent + " (" + Describe() + ")");
        return silent;
    }

    /// <summary>
    ///     The loudness-matching gain the equalizer gives the probe's clip right now, e.g. "gain 1.42 rms 0.0705"
    ///     ("gain 1.00" = left alone / off).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.loudness.gain")]
    private static string LoudnessGain()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("SoundTestHooks.LoudnessGain: called");
        }

        if (!Alive())
        {
            return "Failed: no probe";
        }

        float gain = LoudnessEqualizer.GainFor(_probeSource.clip);
        float rms = ClipMeter.RmsOf(_probeSource.clip);
        return "gain " + gain.ToString("F2", CultureInfo.InvariantCulture) + " rms " +
               rms.ToString("F4", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     EXPERIMENT: the RMS of the probe source's output block and the volume it has - tells whether
    ///     AudioSource.GetOutputData is post-volume.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.loudness.output")]
    private static string LoudnessOutput()
    {
        if (!Alive())
        {
            return "Failed: no probe";
        }

        float[] block = new float[1024];
        _probeSource.GetOutputData(block, 0);
        double sum = 0;
        for (int i = 0; i < block.Length; i++)
        {
            sum += block[i] * block[i];
        }

        string text = "vol " + _probeSource.volume.ToString("F4", CultureInfo.InvariantCulture) + " rms " +
                      Math.Sqrt(sum / block.Length).ToString("F5", CultureInfo.InvariantCulture) + " playing " +
                      _probeSource.isPlaying;
        ModLog.Info("SoundTestHooks: output probe " + text);
        return text;
    }

    /// <summary>Removes the probe (also done by the next Play).</summary>
    [TestHook("SuperSoundSliderThingPlus.sound.clear")]
    private static bool Clear()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("SoundTestHooks.Clear: called");
        }

        if (_cub != null)
        {
            ZNetView view = _cub.GetComponent<ZNetView>();
            if (view != null && ZNetScene.instance != null)
            {
                ZNetScene.instance.Destroy(_cub);
            }
            else
            {
                Object.Destroy(_cub);
            }

            _cub = null;
        }

        if (_probe != null)
        {
            Object.Destroy(_probe);
        }

        _probe = null;
        _probeSource = null;
        return _probe == null;
    }

    // network prefabs (creatures) are listed by the scene; plain effect prefabs are found among the loaded assets
    private static GameObject FindNetPrefab(string name)
    {
        GameObject findNetPrefabResult = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundTestHooks.FindNetPrefab: returns {findNetPrefabResult}");
        }

        return findNetPrefabResult;
    }

    // some sounds are started by game code, not on awake (e.g. the shield wall loop): start them the way the game does
    internal static void StartIfIdle(GameObject root)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundTestHooks.StartIfIdle(root={root})");
        }

        foreach (ZSFX z in root.GetComponentsInChildren<ZSFX>())
        {
            if (!z.m_playOnAwake)
            {
                z.Play();
            }
        }
    }

    /// <summary>
    ///     Does what the mod did to the probe match its factor (volume after the mod / volume the game set = the
    ///     category factor)?
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.probe.scaledRatio")]
    private static bool ProbeScaledRatio(double expected, double tolerance)
    {
        if (!Alive())
        {
            ModLog.Info("SoundTestHooks: AUDIT no probe");
            return false;
        }

        ZSFX z = _probe.GetComponentInChildren<ZSFX>();
        SoundCategory category;
        float raw;
        float scaled;
        if (z == null || !ZsfxCustomUpdatePatch.TryGetLast(z, out category, out raw, out scaled))
        {
            ModLog.Info("SoundTestHooks: AUDIT " + _probe.name + " not seen by the patch yet");
            return false;
        }

        if (raw <= Epsilon0p0005)
        {
            ModLog.Info("SoundTestHooks: AUDIT " + _probe.name + " raw volume " +
                        raw.ToString("F4", CultureInfo.InvariantCulture) +
                        " too low to judge");
            return false;
        }

        double ratio = scaled / raw;
        bool ok = Math.Abs(ratio - expected) <= tolerance;
        ModLog.Info("SoundTestHooks: AUDIT " + _probe.name + " category " + category + " raw " +
                    raw.ToString("F4", CultureInfo.InvariantCulture) +
                    " scaled " + scaled.ToString("F4", CultureInfo.InvariantCulture) + " ratio " +
                    ratio.ToString("F3", CultureInfo.InvariantCulture) + " expected " + expected +
                    " -> " + (ok ? "ok" : "WRONG"));
        return ok;
    }

    /// <summary>
    ///     The shield dome hum source the shield-hum patch tracks (clip, base volume the game gave it, volume after the
    ///     mod).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.hum.info")]
    private static string HumInfo()
    {
        float baseVolume;
        float applied;
        string clip;
        if (!ShieldHumPatch.TryGetLast(out baseVolume, out applied, out clip))
        {
            return "Failed: the patch has not seen the hum source";
        }

        string text = "hum clip " + clip + " base " + baseVolume.ToString("F3", CultureInfo.InvariantCulture) +
                      " applied " + applied.ToString("F3", CultureInfo.InvariantCulture);
        ModLog.Info("SoundTestHooks: HUM " + text);
        return text;
    }

    /// <summary>Is the hum's volume after the mod `expected` x the volume the game gave it?</summary>
    [TestHook("SuperSoundSliderThingPlus.hum.ratioNear")]
    private static bool HumRatioNear(double expected, double tolerance)
    {
        float baseVolume;
        float applied;
        string clip;
        if (!ShieldHumPatch.TryGetLast(out baseVolume, out applied, out clip) || baseVolume <= Epsilon0p0005)
        {
            return false;
        }

        double ratio = applied / baseVolume;
        bool ok = Math.Abs(ratio - expected) <= tolerance;
        ModLog.Info("SoundTestHooks: HUM " + clip + " base " + baseVolume.ToString("F3", CultureInfo.InvariantCulture) +
                    " applied " +
                    applied.ToString("F3", CultureInfo.InvariantCulture) + " ratio " +
                    ratio.ToString("F3", CultureInfo.InvariantCulture) + " expected " + expected + " -> " +
                    (ok ? "ok" : "WRONG"));
        return ok;
    }

    private static bool Alive()
    {
        bool aliveResult = _probe != null && _probeSource != null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundTestHooks.Alive: returns {aliveResult}");
        }

        return aliveResult;
    }

    private static string Describe()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("SoundTestHooks.Describe: called");
        }

        return Alive()
            ? _probe.name + " playing " + _probeSource.isPlaying + " volume " +
              _probeSource.volume.ToString("F4", CultureInfo.InvariantCulture)
            : "no probe";
    }

    private static bool TryParse(string name, out SoundSlider slider)
    {
        bool tryParseResult = Enum.TryParse(name, true, out slider);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundTestHooks.TryParse: returns {tryParseResult}");
        }

        return tryParseResult;
    }

    // effect prefabs are plain assets (no ZNetView), so ZNetScene does not list them: take one of the loaded GameObject
    // assets by name
    internal static GameObject FindPrefab(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundTestHooks.FindPrefab(name={name})");
        }

        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == name && !go.scene.IsValid())
            {
                return go;
            }
        }

        return null;
    }
}
