// ModSettings.cs - All settings in one place (user rule, every mod):

using System.Collections;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

namespace SuperSoundSliderThingPlus.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
internal static class ModSettings
{
    private const float Number100 = 100f;
    private const int Number2 = 2;

    // [General] one switch per group of sliders (PROJECT_RULES 11); the groups are the sections below (user 2026-11-17)
    internal const string SectionMenuSounds = "Game menu sounds";
    internal const string SectionSpecial = "Special adjustments";

    // 1.0.3: POI music overlap, the player's own sound sliders and the list of heard sounds
    internal const string SectionMusic = "Music";
    internal const string SectionCustom = "Custom sounds";
    internal const string SectionList = "Sound list";

    // --- dev-only fixed values (Tunables): not in the config file, KydlTools changes them for testing
    // -----------------------------------
    internal static readonly Tunable<float> ExampleSpeed = new("Example", "ExampleSpeed", 1f, 0f, 10f,
        "Example dev-only value (0-10, with a range as PROJECT_RULES 11 asks): replace or remove. Read it with " +
        "ModSettings.ExampleSpeed.Value.");

    internal static readonly Tunable<float> OwnerRadius = new("Sound", "OwnerRadius", 1.5f, 0.1f, 5f,
        "Dev-only (metres, 0.1-5): a sound belongs to the creature standing within this distance of it (tells a wolf " +
        "pup's sounds from an adult's).");

    internal static readonly Tunable<float> TargetRms = new("Loudness", "TargetRms", 0.1f, 0.01f, 0.5f,
        "Dev-only (RMS 0.01-0.5): the loudness every clip is scaled toward while Equalize is on.");

    internal static readonly Tunable<float> MinGain = new("Loudness", "MinGain", 0.25f, 0.05f, 1f,
        "Dev-only (0.05-1): equalizing never cuts a clip below this factor.");

    internal static readonly Tunable<float> MaxGain = new("Loudness", "MaxGain", 3f, 1f, 8f,
        "Dev-only (1-8): equalizing never boosts a clip above this factor (a very quiet clip stays quiet instead of " +
        "turning into noise).");

    internal static readonly Tunable<float> MeasureSeconds = new("Loudness", "MeasureSeconds", 1f, 0.1f, 5f,
        "Dev-only (seconds 0.1-5): the length of the window from the middle of a clip that is measured.");

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    // no MenuKey: the mod's menu is a set of tabs in the KY hub (F6, KydlCore), see
    // src/Presentation/Hub/Registration/HubTabs.cs One functionality = one [General] switch "Enable <Category>"
    // (PROJECT_RULES 11), only when the mod has several of them, e.g.:
    //   public static ConfigEntry<bool> ColoursEnable; // bound in General as "Enable Colours" with the value of the
    //   old Colours Enable entry; on only when On && ColoursEnable.Value
    // the sliders (D-004, D-011): every one is a MUTE level in percent, 0 = full loudness, 100 = muted; Master, Music
    // and Sound Effects live in [Game menu sounds], the others in [Special adjustments] (user 2026-11-17)
    internal static ConfigEntry<float> MasterMute { get; private set; }
    internal static ConfigEntry<float> EffectsMute { get; private set; }
    internal static ConfigEntry<float> WeatherMute { get; private set; }
    internal static ConfigEntry<float> WolfPupMute { get; private set; }
    internal static ConfigEntry<float> ShieldGeneratorMute { get; private set; }
    internal static ConfigEntry<float> ChickenLoveMute { get; private set; }
    internal static ConfigEntry<float> PortalMute { get; private set; }
    internal static ConfigEntry<float> MusicMute { get; private set; }

    // [General] matching (D-005 step 2): off by default, the player switches it on
    internal static ConfigEntry<bool> EqualizeLoudness { get; private set; }
    internal static ConfigEntry<bool> DefaultsApplied { get; private set; }
    internal static ConfigEntry<bool> MenuSoundsEnable { get; private set; }
    internal static ConfigEntry<bool> SpecialEnable { get; private set; }
    internal static ConfigEntry<bool> PoiMusicEnable { get; private set; }
    internal static ConfigEntry<bool> CustomSoundsEnable { get; private set; }
    internal static ConfigEntry<bool> LogSounds { get; private set; }
    internal static ConfigEntry<MusicOverlapMode> PoiOverlap { get; private set; }

    internal static ConfigEntry<string> CustomSoundNames { get; private set; }

    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// Do the [Game menu sounds] sliders (Master, Music, Sound Effects) work? Enable Mod AND Enable Game Menu Sounds;
    /// read at call time.
    internal static bool MenuSoundsOn => On && (MenuSoundsEnable == null || MenuSoundsEnable.Value);

    /// Do the [Special adjustments] sliders (Portal, Shield Generator, Weather, Wolf Pup, Chicken Love) work? Enable
    /// Mod AND Enable Special Adjustments.
    internal static bool SpecialOn => On && (SpecialEnable == null || SpecialEnable.Value);

    /// Does the POI music rule work? Enable Mod AND Enable POI Music Adjustments; read at call time.
    internal static bool PoiMusicOn => On && (PoiMusicEnable == null || PoiMusicEnable.Value);

    /// Do the player's own sound sliders work? Enable Mod AND Enable Custom Sounds; read at call time.
    internal static bool CustomOn => On && (CustomSoundsEnable == null || CustomSoundsEnable.Value);

    /// Is the list of heard sounds being written? Enable Mod AND [Sound list] Log Sounds; read at call time.
    internal static bool LogSoundsOn => On && LogSounds != null && LogSounds.Value;

    /// The gate of one feature (IFeature.IsEnabled): Enable Mod AND its own [General] Enable <Feature>
    ///     (null = a mod with one feature: Enable Mod only). Read at call time, never cached, so a config change
    ///     applies at once.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        bool featureOnResult = On && (ownEnable == null || ownEnable.Value);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.FeatureOn: returns {featureOnResult}");
        }

        return featureOnResult;
    }

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old(c={c})");
        }

        // OrphanedEntries is not a public member of every BepInEx 5 build: AccessTools finds it (as KydlCore
        // ConfigTools does)
        PropertyInfo orphans = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += Number2)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            bool b;
            if (dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out b))
            {
                {
                    bool oldResult = b;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose($"ModSettings.Old: returns {oldResult} (line 76)");
                    }

                    return oldResult;
                }
            }
        }

        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.Old: returns true (line 80) - inputs (c={c})");
            }

            return true;
        }
    }

    /// Expected outcome: every player entry is bound (returns that check).
    internal static bool Bind(ConfigFile c)
    {
        string[]
            savedLines =
                ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        EnableMod = c.Bind("General", "Enable Mod", Old(c, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First(
                "Switches the whole mod on / off while playing. Off: no effects from this mod; things already built " +
                "stay in the world."));

        // one functionality = one [General] switch "Enable <Category>" (PROJECT_RULES 11); each group of sliders has
        // its own section (user 2026-11-17)
        MenuSoundsEnable = c.Bind("General", "Enable Game Menu Sounds", true,
            "The sliders of [Game menu sounds] (Master, Music, Sound Effects mute) work. Off = they do nothing and " +
            "the game's own volumes stay as they are.");
        SpecialEnable = c.Bind("General", "Enable Special Adjustments", true,
            "The sliders of [Special adjustments] (Portal, Shield Generator, Weather, Wolf Pup, Chicken Love mute) " +
            "work. Off = those sounds are left alone.");
        PoiMusicEnable = c.Bind("General", "Enable POI Music Adjustments", true,
            "Points of interest (memorials, villages, ruins ...) that are close together no longer play their music " +
            "on top of each other: [Music] POI music overlap decides which one plays. Off = the game's own " +
            "behaviour.");
        MusicSettings.BindGeneral(c);
        CustomSoundsEnable = c.Bind("General", "Enable Custom Sounds", true,
            "The sliders of [Custom sounds] (one mute slider for each sound name you write there) work. Off = those " +
            "sounds are left alone.");
        EqualizeLoudness = c.Bind("General", "EqualizeLoudness", true,
            "Match the loudness of sounds: every sound clip is measured once and scaled toward one target loudness, " +
            "so loud sounds come down and quiet ones come up. Off = the game's own balance.");
        DefaultsApplied = c.Bind("General", "DefaultsApplied", false,
            "Set to true once the first world entry has set the category sliders to 50%. Set it to false to apply " +
            "those starting values once more.");

        MasterMute = BindMute(c, SectionMenuSounds, "Master mute", "MasterMute",
            "Master mute level in percent: 0 = every sound at full loudness, 100 = everything muted. Scales all the " +
            "sliders.");
        MusicMute = BindMute(c, SectionMenuSounds, "Music mute", "MusicMute",
            "Mute level in percent for the music (the game's own music slider): 0 = full loudness, 100 = muted.");
        EffectsMute = BindMute(c, SectionMenuSounds, "Sound Effects mute", "SoundEffectsMute",
            "Mute level in percent for all sound effects that have no slider of their own (the game's own sound " +
            "effects slider follows it): 0 = full loudness, 100 = muted.");

        PortalMute = BindMute(c, SectionSpecial, "Portal mute", "PortalMute",
            "Mute level in percent for portal sounds: 0 = full loudness, 100 = muted.");
        ShieldGeneratorMute = BindMute(c, SectionSpecial, "Shield Generator mute", "ShieldGeneratorMute",
            "Mute level in percent for shield generator sounds: 0 = full loudness, 100 = muted.");
        WeatherMute = BindMute(c, SectionSpecial, "Weather mute", "WeatherMute",
            "Mute level in percent for world weather sounds (rain, wind, thunder): 0 = full loudness, 100 = muted.");
        WolfPupMute = BindMute(c, SectionSpecial, "Wolf Pup mute", "WolfPupMute",
            "Mute level in percent for wolf pup sounds: 0 = full loudness, 100 = muted.");
        ChickenLoveMute = BindMute(c, SectionSpecial, "Chicken Love mute", "ChickenLoveMute",
            "Mute level in percent for the chicken love sound: 0 = full loudness, 100 = muted.");

        PoiOverlap = c.Bind(SectionMusic, "POI music overlap", MusicOverlapMode.Closest,
            "What happens when you stand near two points of interest that both play music. Closest: only the one " +
            "nearest to you plays. KeepPlaying: the track that is playing is played to its end and the other one " +
            "waits. Both: the game's own behaviour, the tracks overlap. Boss music always wins over point of " +
            "interest music.");

        MusicSettings.BindMusic(c, SectionMusic);

        CustomSoundNames = c.Bind(SectionCustom, CustomSoundRules.ListKey, string.Empty, ConfigOrder.First(
            "Sounds that get their own mute slider, separated by commas, for example: sfx_wolf_howl, sfx_fire. A " +
            "part of a sound name is enough (it matches every sound whose name contains it; with several matches " +
            "the longest name counts). "
            + "Turn on [Sound list] Log Sounds to see the names of the sounds that play around you. Every name gets " +
            "a slider in this section (0 = full loudness, 100 = muted, multiplied with the other sliders); take " +
            "a name out of the list to remove its slider."));
        LogSounds = c.Bind(SectionList, "Log Sounds", false,
            "Every different sound that plays around you is written once to the BepInEx console / log and to " +
            "BepInEx\\cache\\SuperSoundSliderThingPlus\\sounds-heard.txt (one line each: kind and name). Use the " +
            "names for [Custom sounds]. Leave off while playing normally.");

        // binds the slider of every written name; before DropRemoved, or the file's sliders would be dropped as unknown
        // entries
        CustomSounds.Initialize(c);

        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no effects)"));
        bool coreBound = EnableMod != null && DebugLog != null;
        bool slidersBound = MasterMute != null && ChickenLoveMute != null && DefaultsApplied != null;
        bool bound = coreBound && slidersBound;
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", debug log " + DebugLog.Value + ")");
        return bound;
    }

    /// The mute level (0..100 %) of one slider in its own section; the level the player had under the old [General] key
    /// is carried over.
    private static ConfigEntry<float> BindMute(ConfigFile c, string section, string key, string oldKey,
        string description)
    {
        return c.Bind(section, key, OldFloat(c, 0f, "General", oldKey),
            new ConfigDescription(description, new AcceptableValueRange<float>(0f, 100f)));
    }

    /// The number the player had in an entry that moved or got another name (still in the file as an orphan before
    /// DropRemoved deletes it): the first of the given (section, key, section, key, ...) pairs that holds a number
    /// inside 0..100; the fallback when there is none.
    private static float OldFloat(ConfigFile c, float fallback, params string[] sectionAndKey)
    {
        IDictionary dict = OrphanedEntriesOf(c);
        float found = fallback;
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += Number2)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            float f = 0f;
            bool numeric = dict.Contains(def) &&
                           float.TryParse((dict[def] as string ?? "").Trim(), NumberStyles.Float,
                               CultureInfo.InvariantCulture, out f);
            if (numeric && f >= 0f && f <= Number100)
            {
                found = f;
                break;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.OldFloat(c={c}, fallback={fallback}): returns {found}");
        }

        return found;
    }

    /// OrphanedEntries is not a public member of every BepInEx 5 build: AccessTools finds it (as KydlCore ConfigTools
    /// does); null when this build has none.
    private static IDictionary OrphanedEntriesOf(ConfigFile c)
    {
        PropertyInfo orphans = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.OrphanedEntriesOf(c={c}): returns {dict}");
        }

        return dict;
    }
}
