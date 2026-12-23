// ZsfxCustomUpdatePatch.cs - Scales every sound effect by its category. ZSFX.CustomUpdate sets the AudioSource ...

using System.Globalization;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using SuperSoundSliderThingPlus.Integrations.Valheim;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Integrations.Harmony;

/// <summary>
///     Scales every sound effect by its category. ZSFX.CustomUpdate sets the AudioSource volume to an absolute value on
///     every call (verified in the IL, 2026-11-10), so multiplying afterwards cannot compound; when another mod skips
///     that call, ScaledVolume keeps the unscaled volume. A sound is classified once, the first time it is seen, and
///     recorded for the in-game tests. Inert while the sound feature is off (SoundLevels returns 1).
/// </summary>
[HarmonyPatch(typeof(ZSFX), nameof(ZSFX.CustomUpdate))]
internal static class ZsfxCustomUpdatePatch
{
    private const double LogSeconds = 2d;

    private static readonly ConditionalWeakTable<ZSFX, SoundEntry> Entries = new();
    private static readonly ConditionalWeakTable<ZSFX, SoundEntry>.CreateValueCallback Classify = ClassifyNew;

    [HarmonyPostfix]
    private static void Postfix(ZSFX __instance, AudioSource ___m_audioSource, bool __runOriginal)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundEntry.Postfix", LogSeconds,
                $"SoundEntry.Postfix(__instance={__instance}, ___m_audioSource={___m_audioSource}, " +
                $"__runOriginal={__runOriginal})");
        }

        if (___m_audioSource == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundEntry.Postfix:39", LogSeconds,
                    $"SoundEntry.Postfix: returns (line 39) - inputs (__instance={__instance}, " +
                    $"___m_audioSource={___m_audioSource})");
            }

            return;
        }

        SoundEntry entry = Entries.GetValue(__instance, Classify);
        // this runs for every sound in every frame, and each of these is a call into the engine: read once
        float now = ___m_audioSource.volume;
        AudioClip clip = ___m_audioSource.clip;
        // FiresEasyBakeMeshes skips the game's update for far sounds: the source then holds our own last volume
        float volume = ScaledVolume.BaseOf(__runOriginal, now, entry.Raw, entry.Scaled);
        entry.Raw = volume;
        Rename(entry, clip);
        // `volume` is the unscaled one; the audio heard right now was made with the previous scale applied
        LoudnessEqualizer.Observe(___m_audioSource, volume * entry.LastScale);
        if (!entry.Listed && SoundList.On && ___m_audioSource.isPlaying)
        {
            entry.Listed = true;
            SoundList.Add(SoundList.KindSound, entry.Generic ? entry.Name : __instance.gameObject.name);
        }

        float scale = SoundLevels.Factor(entry.Category) * CustomFactorOf(entry) *
                      LoudnessEqualizer.GainFor(clip);
        // a source without a mixer group (the candle sounds) never meets the game's master volume: apply it here, with
        // the mixer's curve (amplitude = sqrt(volume))
        if (___m_audioSource.outputAudioMixerGroup == null)
        {
            scale *= SoundLevels.UngroupedMasterFactor();
        }

        entry.LastScale = scale;
        entry.Scaled = Mathf.Clamp01(volume * scale); // the engine keeps a volume between 0 and 1
        if (!FloatCompare.Same(entry.Scaled, now))
        {
            ___m_audioSource.volume = entry.Scaled;
        }
    }

    /// <summary>
    ///     A generic sound name (SFX, RandomAmbientBase) follows the clip that plays now; the custom factor is worked
    ///     out again when the name changed.
    /// </summary>
    private static void Rename(SoundEntry entry, AudioClip current)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundEntry.Rename", LogSeconds,
                $"SoundEntry.Rename(object={entry.ObjectName}, clip={(current != null ? "set" : "none")}, known " +
                $"clip={entry.ClipName})");
        }

        if (current == entry.Clip || !entry.Generic)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundEntry.Rename:64", LogSeconds,
                    $"SoundEntry.Rename: returns (line 64) - unchanged, name={entry.Name}");
            }

            return;
        }

        entry.Clip = current;
        entry.ClipName = current != null ? current.name : string.Empty;
        entry.Name = SoundIdentity.Make(entry.ObjectName, entry.RootName, entry.ClipName);
        entry.CustomVersion = -1;
        entry.Listed = false;
    }

    /// <summary>
    ///     The player's own slider for this sound (1 = none): worked out again only when the sliders changed
    ///     (CustomSounds.Version).
    /// </summary>
    private static float CustomFactorOf(SoundEntry entry)
    {
        SoundFeature feature = SoundFeature.Instance;
        if (feature == null || !feature.Running || !ModSettings.CustomOn)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundEntry.CustomFactorOf:62", LogSeconds,
                    $"SoundEntry.CustomFactorOf: returns 1f (line 62) - inputs (entry={entry})");
            }

            return 1f;
        }

        int version = CustomSounds.Version;
        if (entry.CustomVersion != version)
        {
            entry.CustomVersion = version;
            entry.CustomFactor = CustomSounds.FactorFor(entry.Name);
            if (!FloatCompare.Same(entry.CustomFactor, 1f))
            {
                ModLog.Verbose("ZsfxCustomUpdatePatch: '" + entry.Name + "' has its own slider, factor " +
                               entry.CustomFactor.ToString("0.##", CultureInfo.InvariantCulture));
            }
        }

        {
            float customFactorOf = entry.CustomFactor;
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundEntry.CustomFactorOf:71", LogSeconds,
                    $"SoundEntry.CustomFactorOf: returns {customFactorOf} (line 71)");
            }

            return customFactorOf;
        }
    }

    /// <summary>
    ///     Tests: what the patch last saw and did for one sound. Expected outcome: true when the patch has handled the
    ///     sound at least once.
    /// </summary>
    internal static bool TryGetLast(ZSFX sfx, out SoundCategory category, out float raw, out float scaled)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundEntry.TryGetLast(sfx={sfx})");
        }

        SoundEntry entry;
        category = SoundCategory.Effects;
        raw = scaled = 0f;
        if (sfx == null || !Entries.TryGetValue(sfx, out entry))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SoundEntry.TryGetLast: returns false (line 81) - inputs (sfx={sfx})");
            }

            return false;
        }

        category = entry.Category;
        raw = entry.Raw;
        scaled = entry.Scaled;
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SoundEntry.TryGetLast: returns true (line 85) - inputs (sfx={sfx})");
            }

            return true;
        }
    }

    private static SoundEntry ClassifyNew(ZSFX sfx)
    {
        string sound = sfx.gameObject.name;
        string owner = SoundOwner.NameFor(sfx);
        SoundCategory category = SoundClassifier.Classify(sound, owner);
        bool first = SoundRecorder.Record(sound, owner, category);
        if (first)
        {
            ModLog.Verbose("ZsfxCustomUpdatePatch: new sound '" + sound + "' owner '" + owner + "' -> " + category);
        }

        string root = sfx.transform.root != null ? sfx.transform.root.gameObject.name : string.Empty;
        var made = new SoundEntry();
        made.Category = category;
        made.Name = SoundIdentity.Make(sound, root, string.Empty);
        made.ObjectName = sound;
        made.RootName = root;
        made.Generic = SoundIdentity.IsGeneric(CustomSoundRules.Normalise(sound));
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundEntry.ClassifyNew:109", LogSeconds,
                    $"SoundEntry.ClassifyNew: returns entry (line 109) - name={made.Name}, category={category}");
            }

            return made;
        }
    }

    private sealed class SoundEntry
    {
        internal SoundCategory Category;

        internal AudioClip
            // the clip the name was made with (compared by reference: the clip's name is a new string on every read)
            Clip;

        internal float CustomFactor = 1f; // the player's own slider for this sound (1 = none)
        internal int CustomVersion = -1; // CustomSounds.Version the custom factor was worked out with
        internal bool Generic; // the object name does not say what the sound is (worked out once)

        internal float
            LastScale = 1f; // what the volume was multiplied by on the previous call (the heard audio was made with it)

        internal bool Listed; // written to the list of heard sounds

        internal string
            Name = string.Empty; // the sound's name without "(Clone)", lower case: what the player's own sliders match

        internal string
            ObjectName = string.Empty,
            RootName = string.Empty,
            ClipName =
                // what the name was made from (a generic object name is widened with the owner and the clip)
                string.Empty;

        internal float Raw;
        internal float Scaled; // the volume the game set / the volume after the mod scaled it (tests read them)
    }
}
