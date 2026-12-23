// SoundIdentity.cs - Pure rules for what a sound is CALLED (1.0.3). Most sound objects are named after what ...

using System;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Pure rules for what a sound is CALLED (1.0.3). Most sound objects are named after what they are
///     ("sfx_wolf_howl"), but a few are generic: "SFX" is a child object of several creatures (hens and others),
///     "RandomAmbientBase" is the one template the game clones for every random ambient sound and only the clip says
///     which one it is. A generic name alone would give one slider for unrelated sounds, so it is widened to
///     "name/owner/clip" (lower case, no commas): the player can type any part of it.
/// </summary>
internal static class SoundIdentity
{
    private const double LogSeconds = 2d;

    private static readonly string[] GenericNames =
        { "sfx", "randomambientbase", "audio", "sound", "audiosource", "gameobject" };

    /// <summary>Expected outcome: true when the (normalised) object name does not say what the sound is.</summary>
    internal static bool IsGeneric(string normalisedName)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundIdentity.IsGeneric(normalisedName={normalisedName})");
        }

        bool generic = string.IsNullOrEmpty(normalisedName) || Array.IndexOf(GenericNames, normalisedName) >= 0;
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundIdentity.IsGeneric:26", LogSeconds,
                    $"SoundIdentity.IsGeneric: returns {generic} (line 26) - inputs (normalisedName={normalisedName})");
            }

            return generic;
        }
    }

    /// <summary>
    ///     Expected outcome: the name the sound goes by. A specific name stays as it is; a generic one becomes
    ///     "name/owner/clip" with the parts that exist (the owner is the root object's name and is left out when it is
    ///     the object itself or generic; the clip is left out while none is playing yet). All parts are normalised (no
    ///     "(Clone)", lower case).
    /// </summary>
    internal static string Make(string objectName, string rootName, string clipName)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundIdentity.Make(objectName={objectName}, rootName={rootName}, clipName={clipName})");
        }

        string name = CustomSoundRules.Normalise(objectName);
        if (!IsGeneric(name))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundIdentity.Make:36", LogSeconds,
                    $"SoundIdentity.Make: returns {name} (line 36) - inputs (objectName={objectName})");
            }

            return name;
        }

        string owner = CustomSoundRules.Normalise(rootName);
        string clip = CustomSoundRules.Normalise(clipName).Replace(',', '_').Replace(';', '_');
        string result = name;
        if (!IsGeneric(owner))
        {
            result += "/" + owner.Replace(',', '_').Replace(';', '_');
        }

        if (clip.Length > 0 && clip != name)
        {
            result += "/" + clip;
        }

        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundIdentity.Make:43", LogSeconds,
                    $"SoundIdentity.Make: returns {result} (line 43) - inputs (objectName={objectName}, " +
                    $"rootName={rootName}, clipName={clipName})");
            }

            return result;
        }
    }
}
