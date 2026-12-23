// SoundFeature.cs - The sound feature adapter (MIGRATION_DECISIONS A4): wires the SetMute handler once, ...

using System;
using System.Globalization;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Bootstrap;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Application;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Execution;
using SuperSoundSliderThingPlus.Integrations.Valheim;
using SuperSoundSliderThingPlus.Presentation.Hub.Commands;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

/// <summary>
///     The sound feature adapter (MIGRATION_DECISIONS A4): wires the SetMute handler once, and on Start / Stop adds /
///     removes what the feature contributes (the master sync; its sliders are config entries the KY hub shows in its
///     config tabs). The Harmony patches in Integrations/Harmony read the factors through <see cref="SoundLevels" />
///     while <see cref="Running" />. Gate: Enable Mod only (one functionality). The master slider IS the game's master
///     volume (D-017): a change of the slider is pushed to the game, the game's volume (also at game start) is pulled
///     into the slider; the first time the game starts with the mod installed the category sliders start at 50 (D-018).
/// </summary>
internal sealed class SoundFeature : IFeature
{
    private const double LogSeconds = 2d;

    internal const string FeatureId = "sound";

    internal const float FirstRunMute = 50f;
    internal const float TickSeconds = 0.5f;
    internal const float SaveDelaySeconds = 1.5f;

    // the first-run 50% applies to the category sliders; Effects, Music and Master follow the game's own volumes
    // instead
    private static readonly SoundSlider[] Categories =
    {
        SoundSlider.Weather, SoundSlider.WolfPup, SoundSlider.ShieldGenerator, SoundSlider.ChickenLove,
        SoundSlider.Portal
    };

    // the sliders that ARE a game volume (D-017, D-023): mute = (1 - volume) x 100, synced both ways
    private static readonly SoundSlider[] Synced = { SoundSlider.Master, SoundSlider.Music, SoundSlider.Effects };

    private readonly DependencyRegistry _deps;
    private float _nextTick;
    private bool _pulling;
    private float _saveAt = -1f;

    internal SoundFeature(DependencyRegistry deps)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundFeature.SoundFeature(deps={deps})");
        }

        _deps = deps;
        var executor = new MuteExecutor(new LocalSoundOwnership(), SetMute); // method group bound once
        deps.Commands.Register(new SetMuteHandler(executor, deps.Trace));
        Instance = this;
    }

    internal static SoundFeature Instance { get; private set; }

    /// <summary>True while the feature is started (the patches only act then).</summary>
    internal bool Running { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabledResult = ModSettings.FeatureOn(null);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundFeature.IsEnabled: returns {isEnabledResult}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        Running = true;
        ModSettings.MasterMute.SettingChanged += OnMasterChanged;
        ModSettings.MusicMute.SettingChanged += OnMusicChanged;
        ModSettings.EffectsMute.SettingChanged += OnEffectsChanged;
        Pull();
        GameVolume.Apply(true);
        ApplyFirstRunDefaults();
        ModLog.State("sound feature", "stopped", "started",
            "patches act, master follows the game volume (the sliders are in the hub's config tabs, no own tab)");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModSettings.MasterMute.SettingChanged -= OnMasterChanged;
        ModSettings.MusicMute.SettingChanged -= OnMusicChanged;
        ModSettings.EffectsMute.SettingChanged -= OnEffectsChanged;
        GameVolume.Apply(false); // the game's own sound effects volume applies again
        ModLog.State("sound feature", "started", "stopped", "patches leave the sounds alone");
        return !Running;
    }

    /// <summary>
    ///     Game -> slider: the master, music and sound effects sliders take the game's volumes. Expected outcome: true
    ///     when every slider matches or was set.
    /// </summary>
    internal bool Pull()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundFeature.Pull", LogSeconds,
                $"SoundFeature.Pull: running={Running}, game sfx volume={GameVolume.Sfx():0.###}");
        }

        if (!Running || !ModSettings.MenuSoundsOn)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundFeature.Pull:82", LogSeconds,
                    $"SoundFeature.Pull: returns false (line 82) - when !_running || !ModSettings.MenuSoundsOn: " +
                    $"_running={Running}, ModSettings.MenuSoundsOn={ModSettings.MenuSoundsOn}");
            }

            return false;
        } // [Game menu sounds] switched off: the game's volumes stay the game's

        bool ok = true;
        foreach (SoundSlider slider in Synced)
        {
            ok &= PullOne(slider);
        }

        bool pull = ok;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundFeature.Pull:85", LogSeconds, $"SoundFeature.Pull: returns {pull} (line 85)");
        }

        return pull;
    }

    private bool PullOne(SoundSlider slider)
    {
        OperationResponse<float> mute = MasterVolumeRules.MuteFromVolume(GameVolume.Get(KeyOf(slider)));
        if (!mute.IsSuccess)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundFeature.PullOne:91", LogSeconds,
                    $"SoundFeature.PullOne: returns false (line 91) - inputs (slider={slider})");
            }

            return false;
        }

        if (MasterVolumeRules.SameMute(SoundLevels.MuteOf(slider), mute.Value))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundFeature.PullOne:92", LogSeconds,
                    $"SoundFeature.PullOne: returns true (line 92) - inputs (slider={slider})");
            }

            return true;
        }

        _pulling = true; // the change event must not echo the value back into the game
        try
        {
            OperationResponse<float> r = SoundCommands.SetMute(_deps.Commands, slider, mute.Value);
            ModLog.State(slider + " mute", "slider", "game volume",
                "pulled " + mute.Value.ToString("0.#", CultureInfo.InvariantCulture) + " from the game: " + r);
            return r.IsSuccess;
        }
        finally
        {
            _pulling = false;
        }
    }

    /// <summary>
    ///     A few times a second: follows the game's master volume, applies the first-run defaults, saves a pushed
    ///     volume. Cheap and throttled.
    /// </summary>
    internal void Tick()
    {
        if (!Running || Time.unscaledTime < _nextTick)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundFeature.Tick:106", LogSeconds,
                    $"SoundFeature.Tick: returns (line 106) - when !_running || Time.unscaledTime < _nextTick: " +
                    $"_running={Running}, Time.unscaledTime={Time.unscaledTime}, _nextTick={_nextTick}");
            }

            return;
        }

        _nextTick = Time.unscaledTime + TickSeconds;
        Pull();
        if (GameVolume.Reassert())
        {
            ModLog.Verbose(
                $"SoundFeature: the game re-applied its sound effects volume, set back to master only (the slider " +
                $"does that per sound) - master mute {ModSettings.MasterMute.Value}");
        }

        ApplyFirstRunDefaults();
        if (_saveAt >= 0f && Time.unscaledTime >= _saveAt)
        {
            _saveAt = -1f;
            GameVolume.Save();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("sound.tick", LogSeconds, "SoundFeature: master mute " +
                                                   SoundLevels.MuteOf(SoundSlider.Master)
                                                       .ToString("0.#", CultureInfo.InvariantCulture) +
                                                   ", game volume " +
                                                   GameVolume.Master().ToString("F2", CultureInfo.InvariantCulture)
                                                   + ", first-run defaults " +
                                                   (ModSettings.DefaultsApplied.Value ? "done" : "pending"));
        }
    }

    /// <summary>Slider -> game (the hub, the settings tab or the config file changed a synced slider).</summary>
    private void OnMasterChanged(object sender, EventArgs e)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundFeature.OnMasterChanged(sender={sender}, e={e})");
        }

        Push(SoundSlider.Master);
    }

    private void OnMusicChanged(object sender, EventArgs e)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundFeature.OnMusicChanged(sender={sender}, e={e})");
        }

        Push(SoundSlider.Music);
    }

    private void OnEffectsChanged(object sender, EventArgs e)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundFeature.OnEffectsChanged(sender={sender}, e={e})");
        }

        Push(SoundSlider.Effects);
    }

    private void Push(SoundSlider slider)
    {
        if (!Running || _pulling || !ModSettings.MenuSoundsOn)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SoundFeature.Push: returns (line 127) - inputs (slider={slider})");
            }

            return;
        }

        OperationResponse<float> volume = MasterVolumeRules.VolumeFromMute(SoundLevels.MuteOf(slider));
        if (!volume.IsSuccess)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SoundFeature.Push: returns (line 129) - inputs (slider={slider})");
            }

            return;
        }

        string key = KeyOf(slider);
        if (MasterVolumeRules.SameMute(MasterVolumeRules.MuteFromVolume(GameVolume.Get(key)).Value,
                SoundLevels.MuteOf(slider)))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SoundFeature.Push: returns (line 131) - inputs (slider={slider})");
            }

            return;
        }

        GameVolume.Write(key, volume.Value);
        _saveAt = Time.unscaledTime + SaveDelaySeconds;
        ModLog.State("game " + key, "game", "slider",
            "pushed " + volume.Value.ToString("F2", CultureInfo.InvariantCulture) + " into the game's " + key);
    }

    private static string KeyOf(SoundSlider slider)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundFeature.KeyOf", LogSeconds, $"SoundFeature.KeyOf(slider={slider})");
        }

        switch (slider)
        {
            case SoundSlider.Music:
            {
                const string keyOf = GameVolume.MusicKey;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SoundFeature.KeyOf:142", LogSeconds, $"SoundFeature.KeyOf: returns {keyOf} (line " +
                                                                       $"142)");
                }

                return keyOf;
            }
            case SoundSlider.Effects:
            {
                const string keyOfResult = GameVolume.SfxKey;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SoundFeature.KeyOf:143", LogSeconds,
                        $"SoundFeature.KeyOf: returns {keyOfResult} (line 143)");
                }

                return keyOfResult;
            }
            default:
            {
                const string keyOfValue = GameVolume.MasterKey;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SoundFeature.KeyOf:144", LogSeconds,
                        $"SoundFeature.KeyOf: returns {keyOfValue} (line 144)");
                }

                return keyOfValue;
            }
        }
    }

    // D-018: the first time the mod runs after install (no DefaultsApplied yet) the category sliders start at 50; after
    // that the player's values stand.
    private void ApplyFirstRunDefaults()
    {
        if (ModSettings.DefaultsApplied.Value)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundFeature.ApplyFirstRunDefaults:151", LogSeconds,
                    $"SoundFeature.ApplyFirstRunDefaults: returns (line 151) - when " +
                    $"ModSettings.DefaultsApplied.Value: " +
                    $"ModSettings.DefaultsApplied.Value={ModSettings.DefaultsApplied.Value}");
            }

            return;
        }

        foreach (SoundSlider slider in Categories)
        {
            SoundCommands.SetMute(_deps.Commands, slider, FirstRunMute);
        }

        ModSettings.DefaultsApplied.Value = true;
        ModLog.State("first-run defaults", "pending", "applied",
            "category sliders set to " + FirstRunMute.ToString("0", CultureInfo.InvariantCulture) + "%");
    }

    private static void SetMute(SoundSlider slider, float level)
    {
        ConfigEntry<float> entry = SoundLevels.EntryOf(slider);
        ModLog.State("mute " + slider, entry.Value.ToString("0.##", CultureInfo.InvariantCulture),
            level.ToString("0.##", CultureInfo.InvariantCulture),
            "SetMute command, owner checked");
        entry.Value = level;
    }
}
