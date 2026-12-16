// VolumeTestHooks.cs - DrakesTestLab hooks for the game volume preferences and the mixer (split from SoundTestHooks).

using System;
using System.Globalization;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Integrations.Valheim;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the game volume preferences and the mixer volume (same rules as SoundTestHooks).
/// </summary>
internal static class VolumeTestHooks
{
    private static float _savedGame = float.NaN;

    /// <summary>The game's own master volume (the saved preference, 0..1).</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.game")]
    private static double VolumeGame()
    {
        double volumeGameResult = Math.Round(GameVolume.Master(), 3);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"VolumeTestHooks.VolumeGame: returns {volumeGameResult}");
        }

        return volumeGameResult;
    }

    /// <summary>
    ///     Simulates the player confirming a new master volume in the game's settings (stores the preference only; the
    ///     mod must notice it).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.volume.setGame")]
    private static string VolumeSetGame(double value)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"VolumeTestHooks.VolumeSetGame(value={value})");
        }

        PlatformPrefs.SetFloat(GameVolume.MasterKey, (float)value);
        return "stored " + value;
    }

    /// <summary>One stored game volume by preference key (MasterVolume, SfxVolume, MusicVolume), 0..1.</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.getKey")]
    private static double VolumeGetKey(string key)
    {
        double volumeGetKeyResult = Math.Round(GameVolume.Get(key), 3);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"VolumeTestHooks.VolumeGetKey: returns {volumeGetKeyResult}");
        }

        return volumeGetKeyResult;
    }

    /// <summary>
    ///     Simulates the game's own audio settings: stores one volume and applies it the way the game does (SFX: master
    ///     x sfx straight into the mixer).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.volume.setKey")]
    private static string VolumeSetKey(string key, double value)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"VolumeTestHooks.VolumeSetKey(key={key}, value={value})");
        }

        PlatformPrefs.SetFloat(key, (float)value);
        Func<string, float> g = GameVolume.Get;
        AudioMan.SetSFXVolume(g(GameVolume.MasterKey) * g(GameVolume.SfxKey));
        MusicMan.m_masterMusicVolume = g(GameVolume.MasterKey) * g(GameVolume.MusicKey);
        return "stored " + key + " " + value;
    }

    /// <summary>The music volume the game plays at right now (master x music).</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.music")]
    private static double VolumeMusic()
    {
        double volumeMusicResult = Math.Round(MusicMan.m_masterMusicVolume, 3);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"VolumeTestHooks.VolumeMusic: returns {volumeMusicResult}");
        }

        return volumeMusicResult;
    }

    /// <summary>The mixer's SFX volume right now.</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.mixer")]
    private static double VolumeMixer()
    {
        double volumeMixerResult = Math.Round(GameVolume.Sfx(), 3);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"VolumeTestHooks.VolumeMixer: returns {volumeMixerResult}");
        }

        return volumeMixerResult;
    }

    /// <summary>Remembers the player's real master volume before a test changes it.</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.save")]
    private static double VolumeSave()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("VolumeTestHooks.VolumeSave: called");
        }

        _savedGame = GameVolume.Master();
        return _savedGame;
    }

    /// <summary>Puts the remembered master volume back (and the mod follows it).</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.restore")]
    private static string VolumeRestore()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("VolumeTestHooks.VolumeRestore: called");
        }

        if (float.IsNaN(_savedGame))
        {
            return "Failed: nothing saved";
        }

        GameVolume.Write(GameVolume.MasterKey, _savedGame);
        GameVolume.Save();
        return "restored " + _savedGame.ToString("F3", CultureInfo.InvariantCulture);
    }

    /// <summary>Is the mixer's SFX volume (game master x sfx) at zero?</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.sfxSilent")]
    private static bool VolumeSfxSilent()
    {
        bool volumeSfxSilentResult = GameVolume.Sfx() < 0.001f;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"VolumeTestHooks.VolumeSfxSilent: returns {volumeSfxSilentResult}");
        }

        return volumeSfxSilentResult;
    }

    /// <summary>Is the mixer's SFX volume audible (above zero)?</summary>
    [TestHook("SuperSoundSliderThingPlus.volume.sfxAudible")]
    private static bool VolumeSfxAudible()
    {
        bool volumeSfxAudibleResult = GameVolume.Sfx() > 0.001f;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"VolumeTestHooks.VolumeSfxAudible: returns {volumeSfxAudibleResult}");
        }

        return volumeSfxAudibleResult;
    }
}
