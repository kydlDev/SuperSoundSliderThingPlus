// AudioManPatch.cs - Keeps the master mute slider and the game's master volume the same control: at game ...

using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

namespace SuperSoundSliderThingPlus.Integrations.Harmony;

/// <summary>
///     Keeps the master mute slider and the game's master volume the same control: at game start (AudioMan.Start has
///     just applied the saved volume) and a few times a second afterwards, the slider follows the game. The other
///     direction is the slider's own change event. AudioMan exists in the main menu too, so this also works before a
///     world is loaded.
/// </summary>
// class-level attribute: Harmony's PatchAll only looks at classes that carry one, the methods below name their own
// targets
[HarmonyPatch]
internal static class AudioManPatch
{
    private const double LogSeconds = 2d;

    [HarmonyPatch(typeof(AudioMan), "Start")]
    [HarmonyPostfix]
    private static void Started()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AudioManPatch.Started: AudioMan.Start ran, feature={SoundFeature.Instance != null}");
        }

        SoundFeature feature = SoundFeature.Instance;
        if (feature != null)
        {
            feature.Pull();
        }
    }

    [HarmonyPatch(typeof(AudioMan), "Update")]
    [HarmonyPostfix]
    private static void Updated()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("AudioManPatch.Updated", LogSeconds,
                $"AudioManPatch.Updated: AudioMan.Update ran, feature={SoundFeature.Instance != null}");
        }

        SoundFeature feature = SoundFeature.Instance;
        if (feature != null)
        {
            feature.Tick();
        }
    }
}
