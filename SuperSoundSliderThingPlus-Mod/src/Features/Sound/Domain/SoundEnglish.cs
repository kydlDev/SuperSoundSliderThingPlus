// SoundEnglish.cs - Pure rules for the English name of a sound (1.0.3): sound name -> English name. A few ...

using System;
using System.Collections.Generic;
using System.Text;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Pure rules for the English name of a sound (1.0.3): sound name -> English name. A few well known sounds have a
///     hand-written name; every other one gets a readable name made from its own ("sfx_wolf_howl" -> "Wolf howl"). The
///     mute level lives in the player's slider for that sound name.
/// </summary>
internal static class SoundEnglish
{
    private const double LogSeconds = 2d;

    private static readonly string[] Prefixes = { "sfx_", "vfx_", "fx_", "amb_" };

    private static readonly Dictionary<string, string> Curated = new()
    {
        { "sfx", "Creature sound (for example a hen)" },
        { "randomambientbase", "Random ambient sound (wind, birds, insects)" },
        { "fx_hen_love", "Chicken in love (hen)" },
        { "fx_chicken_pet", "Chicken petted" },
        { "fx_chicken_lay_egg", "Chicken lays an egg" },
        { "fx_chicken_birth", "Chicken hatches" },
        { "sfx_chicken_idle_vocal", "Chicken clucking" },
        { "sfx_chicken_idle_wingflap", "Chicken flapping its wings" },
        { "sfx_wolf_haul", "Wolf howl" },
        { "sfx_wolf_love", "Wolf in love (taming)" },
        { "sfx_wolf_birth", "Wolf pup born" },
        { "sfx_boar_love", "Boar in love" },
        { "vfx_lox_love", "Lox in love" },
        { "sfx_fire_loop", "Fire burning" },
        { "sfx_shieldgenerator_powered_loop", "Shield generator humming" },
        { "sfx_shieldgenerator_lowfuel_loop", "Shield generator low on fuel" },
        { "sfx_shieldgenerator_wall_loop", "Shield generator wall humming" }
    };

    /// <summary>
    ///     Expected outcome: the English name of the sound (hand-written when known, otherwise made from the name);
    ///     empty for an empty name. Generic widened names ("sfx/hen/hen_cluck") name their last part.
    /// </summary>
    internal static string Of(string normalisedSound)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundEnglish.Of(normalisedSound={normalisedSound})");
        }

        if (string.IsNullOrEmpty(normalisedSound))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundEnglish.Of:44", LogSeconds,
                    $"SoundEnglish.Of: returns (empty) (line 44) - inputs (normalisedSound={normalisedSound})");
            }

            return string.Empty;
        }

        string text;
        if (Curated.TryGetValue(normalisedSound, out text))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundEnglish.Of:46", LogSeconds,
                    $"SoundEnglish.Of: returns {text} (line 46) - inputs (normalisedSound={normalisedSound})");
            }

            return text;
        }

        int slash = normalisedSound.LastIndexOf('/');
        string part = slash >= 0 && slash < normalisedSound.Length - 1
            ? normalisedSound.Substring(slash + 1)
            : normalisedSound;
        string made = Made(part);
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundEnglish.Of:50", LogSeconds,
                    $"SoundEnglish.Of: returns {made} (line 50) - inputs (normalisedSound={normalisedSound})");
            }

            return made;
        }
    }

    private static string Made(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundEnglish.Made(name={name})");
        }

        string original = name;
        foreach (string prefix in Prefixes)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length)
            {
                name = name.Substring(prefix.Length);
                break;
            }
        }

        var sb = new StringBuilder(name.Length);
        foreach (char c in name)
        {
            sb.Append(c == '_' || c == '-' ? ' ' : c);
        }

        string words = sb.ToString().Trim();
        string result = words.Length == 0 ? original : char.ToUpperInvariant(words[0]) + words.Substring(1);
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SoundEnglish.Made:63", LogSeconds,
                    $"SoundEnglish.Made: returns {result} (line 63) - inputs (name={name})");
            }

            return result;
        }
    }
}
