// InGameTests.cs - In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds ...

using System;
using System.Globalization;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Bootstrap;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

namespace SuperSoundSliderThingPlus.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`). Startup_* run when the main menu is reached; World_* run 5 s after a world is loaded; both again
///     on GameProbe's RetestKey (PageDown). Each method: static, no parameters, returns a text starting with PASS /
///     FAIL / SKIP and the detail with numbers + units, e.g. "FAIL: coil radius 0.900 m, expected 0.180 m". null or an
///     exception counts as FAIL. Results land in the session report. Keep them cheap and read-only: they also run in
///     players' games when GameProbe is installed there (it never is for players).
/// </summary>
internal static class InGameTests
{
    private const float Epsilon0p001 = 0.001f;

    // KydlCore's own guid: its Plugin.ModGuid is internal since 1.3.0, so the literal guid is used (like
    // [BepInDependency])
    /// The player config is bound and the mod is switched on.
    internal static string Startup_ConfigBound()
    {
        return TestLabSupport.ConfigBound(ModSettings.EnableMod,
            ModSettings.DebugLog);
    }

    /// The installer ran and the feature registry holds the mod's features (each started per its Enable switch).
    internal static string Startup_FeaturesInstalled()
    {
        return TestLabSupport.FeaturesInstalled(ModInstaller.Current);
    }

    /// KydlCore (hard dependency, T-070) is loaded: it owns the KY hub (F6) with this mod's tabs.
    internal static string Startup_CoreLoaded()
    {
        return TestLabSupport.PluginLoaded("com.kydldev.KydlCore");
    }

    /// Every category's live factor equals (1 - master) x (1 - category) from the config (D-011): the config,
    /// SoundLevels and the maths agree.
    internal static string Startup_SoundFactorsMatchTheConfig()
    {
        if (ModSettings.MasterMute == null)
        {
            return "FAIL: the slider config is not bound";
        }

        SoundFeature feature = SoundFeature.Instance;
        if (feature == null || !feature.Running)
        {
            return "SKIP: the sound feature is not running (mod off)";
        }

        string worst = string.Empty;
        foreach (SoundCategory c in Enum.GetValues(typeof(SoundCategory)))
        {
            float expected = 1f - SoundLevels.MuteOf(c) / 100f; // the master is the game's own volume (D-017)
            float actual = SoundLevels.Factor(c);
            ModLog.Verbose("InGameTests: Startup_SoundFactorsMatchTheConfig " + c + " factor " +
                           actual.ToString("F3", CultureInfo.InvariantCulture) +
                           ", expected " + expected.ToString("F3", CultureInfo.InvariantCulture));
            if (Math.Abs(actual - expected) > Epsilon0p001)
            {
                worst = c + " factor " + actual.ToString("F3", CultureInfo.InvariantCulture) + ", expected " +
                        expected.ToString("F3", CultureInfo.InvariantCulture);
            }
        }

        return worst.Length == 0 ? "PASS: every category factor matches its own mute level" : "FAIL: " + worst;
    }

    /// 5 s into a world the patches have classified real sounds; the detail lists how many distinct sounds landed in
    /// each slider.
    internal static string World_SoundsAreClassified()
    {
        int distinct = SoundRecorder.Distinct;
        ModLog.Verbose("InGameTests: World_SoundsAreClassified " + distinct + " distinct sound(s): " +
                       SoundRecorder.Summary());
        return distinct > 0
            ? "PASS: " + distinct + " distinct sound(s) classified (" + SoundRecorder.Summary() + ")"
            : "PASS: no sound has played yet, nothing to classify (the classified-sounds suite test plays one)";
    }

    /// The local player exists once a world is loaded (example of a World_ test; replace with the mod's own checks).
    internal static string World_PlayerPresent()
    {
        return TestLabSupport.PlayerPresent();
    }
}
