using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

/// <summary>
/// The player's own sound sliders (1.0.3), stored like ChestSnapping's adjusted prefabs: [Custom sounds] "Sound names" lists the names, and every name
/// has its own mute slider entry in the same section, bound live when the name is written and removed when it is taken out. Writing a name in the F1
/// manager, the F6 hub or the cfg file all do the same. A config change only marks the cache stale (it can come from the file watcher); the next read
/// on the main thread rebuilds it.
/// </summary>
internal static class CustomSounds
{
    private static readonly Dictionary<string, ConfigEntry<float>> Bound = new Dictionary<string, ConfigEntry<float>>(StringComparer.Ordinal);
    private static List<string> _names = new List<string>();
    private static ConfigFile _config;
    private static volatile bool _stale = true;
    private static int _version;
    private static volatile bool _refreshManager;

    /// <summary>Changes on every rebuild (a name, a slider value or any other setting changed): a sound that cached its factor compares it.</summary>
    internal static int Version { get { Ensure(); return _version; } }

    /// <summary>Called once from ModSettings.Bind after [Custom sounds] Sound names is bound. Expected outcome: how many names have a slider.</summary>
    internal static int Initialize(ConfigFile config)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.Initialize(config={config})");
        _config = config;
        _config.SettingChanged += (s, e) => _stale = true;
        { var returnedAt34 = Sync(); if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Initialize:34", 2d, $"CustomSounds.Initialize: returns {returnedAt34} (line 34)"); return returnedAt34; }
    }

    /// <summary>The names that have a slider, in the order they were written.</summary>
    internal static List<string> Names()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.Names(): {_names.Count} name(s), stale={_stale}");
        Ensure();
        { var returnedAt42 = new List<string>(_names); if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.Names: returns {returnedAt42} (line 42)"); return returnedAt42; }
    }

    /// <summary>
    /// Expected outcome: the loudness factor 0..1 of the best matching name for the (normalised) sound name; 1 when no name matches or the feature is off
    /// (Enable Mod / Enable Custom Sounds).
    /// </summary>
    internal static float FactorFor(string normalisedSound)
    {
        if (RuleLog.IsOn()) ModLog.Every("CustomSounds.FactorFor", 2d, $"CustomSounds.FactorFor(normalisedSound={normalisedSound})");
        if (!ModSettings.CustomOn) { if (RuleLog.IsOn()) ModLog.Every("CustomSounds.FactorFor:52", 2d, $"CustomSounds.FactorFor: returns 1f (line 52) - inputs (normalisedSound={normalisedSound})"); return 1f; }
        Ensure();
        int at = CustomSoundRules.BestMatch(_names, normalisedSound);
        ConfigEntry<float> entry;
        if (at < 0 || !Bound.TryGetValue(_names[at], out entry)) { if (RuleLog.IsOn()) ModLog.Every("CustomSounds.FactorFor:56", 2d, $"CustomSounds.FactorFor: returns 1f (line 56) - inputs (normalisedSound={normalisedSound})"); return 1f; }
        { var returnedAt57 = CustomSoundRules.Factor(entry.Value); if (RuleLog.IsOn()) ModLog.Every("CustomSounds.FactorFor:57", 2d, $"CustomSounds.FactorFor: returns {returnedAt57} (line 57)"); return returnedAt57; }
    }

    /// <summary>The slider entry of a name (null when the name has none).</summary>
    internal static ConfigEntry<float> EntryOf(string name)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.EntryOf(name={name})");
        Ensure();
        ConfigEntry<float> entry;
        bool found = Bound.TryGetValue(CustomSoundRules.Normalise(name), out entry);
        if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.EntryOf: returns {(found ? "the slider" : "null")} for '{name}'");
        return found ? entry : null;
    }

    /// <summary>Adds a name (its slider appears at 0). Expected outcome: true when the name has a slider afterwards.</summary>
    internal static bool Add(string name)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.Add(name={name})");
        string wanted = CustomSoundRules.Normalise(name);
        if (!CustomSoundRules.IsValid(wanted)) { if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Add:65", 2d, $"CustomSounds.Add: returns false (line 65) - inputs (name={name})"); return false; }
        ModSettings.CustomSoundNames.Value = CustomSoundRules.AddName(ModSettings.CustomSoundNames.Value, wanted);
        Sync();
        { var returnedAt68 = Bound.ContainsKey(wanted); if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Add:68", 2d, $"CustomSounds.Add: returns {returnedAt68} (line 68)"); return returnedAt68; }
    }

    /// <summary>Removes a name and its slider. Expected outcome: true when the name was there.</summary>
    internal static bool Remove(string name)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.Remove(name={name})");
        string wanted = CustomSoundRules.Normalise(name);
        bool was = Bound.ContainsKey(wanted);
        ModSettings.CustomSoundNames.Value = CustomSoundRules.RemoveName(ModSettings.CustomSoundNames.Value, wanted);
        Sync();
        { var returnedAt79 = was && !Bound.ContainsKey(wanted); if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Remove:79", 2d, $"CustomSounds.Remove: returns {returnedAt79} (line 79)"); return returnedAt79; }
    }

    /// <summary>
    /// Every frame from Plugin.Update (main thread): a name written in the F1 manager, the F6 hub or the cfg file gets its slider bound the next frame, before the F6 page
    /// (which redraws about 250 ms after a setting changed) looks at the config; a sound that is never played would otherwise leave the slider unbound. Expected outcome: true when it rebuilt.
    /// </summary>
    internal static bool Pump()
    {
        bool rebuild = _config != null && _stale;
        if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Pump", 2d, $"CustomSounds.Pump: rebuild={rebuild}, names={_names.Count}");
        if (rebuild) Sync();
        if (_refreshManager) { _refreshManager = false; KydlCore.Common.ConfigManagerRefresh.Rebuild(); }
        { if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Pump:rebuilt", 2d, $"CustomSounds.Pump: returns {rebuild} - names={_names.Count}, version={_version}"); return rebuild; }
    }

    private static void Ensure()
    {
        if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Ensure", 2d, $"CustomSounds.Ensure(): config bound={_config != null}, stale={_stale}");
        if (_config == null || !_stale) { if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Ensure:85", 2d, $"CustomSounds.Ensure: returns (line 85) - config bound={_config != null}, stale={_stale}"); return; }
        Sync();
    }

    /// <summary>Makes the bound sliders match the list: binds the sliders of new names, removes those of names that left, rebuilds the cache. Expected outcome: how many sliders exist.</summary>
    private static int Sync()
    {
        _stale = false;
        List<string> wanted = CustomSoundRules.ParseList(ModSettings.CustomSoundNames.Value);
        var added = new List<string>();
        foreach (string name in wanted)
        {
            if (Bound.ContainsKey(name)) continue;
            Bound[name] = Bind(name);
            added.Add(name);
        }

        var gone = new List<string>();
        foreach (string name in Bound.Keys) if (!wanted.Contains(name)) gone.Add(name);
        if (gone.Count > 0) Unbind(gone);
        _names = wanted;
        _version++;
        if (added.Count > 0 || gone.Count > 0)
        {
            _config.Save();
            _refreshManager = true;   // the F1 manager keeps its own list: Pump asks it to rebuild on the next frame (not inside its own OnGUI call), so the new slider shows now, not after it is closed and opened
            ModLog.Info("CustomSounds: sliders now " + (wanted.Count == 0 ? "<none>" : string.Join(", ", wanted.ToArray())) + " - added " + added.Count + ", removed " + gone.Count);
        }

        if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.Sync: {wanted.Count} name(s), version {_version}, added {added.Count}, removed {gone.Count}");
        return Bound.Count;
    }

    private static ConfigEntry<float> Bind(string name)
    {
        if (RuleLog.IsOn()) ModLog.Every("CustomSounds.Bind", 2d, $"CustomSounds.Bind(name={name})");
        return _config.Bind(ModSettings.SectionCustom, name, 0f, new ConfigDescription(
            "Mute level in percent for every sound whose name contains '" + name + "': 0 = full loudness, 100 = muted. Multiplied with the other sliders.",
            new AcceptableValueRange<float>(0f, 100f)));
    }

    private static string EnglishNote(string name)
    {
        string english = SuperSoundSliderThingPlus.Features.Sound.Domain.SoundEnglish.Of(name);
        string note = english.Length > 0 && !english.Equals(name, System.StringComparison.OrdinalIgnoreCase) ? " (" + english + ")" : string.Empty;
        { if (RuleLog.IsOn()) ModLog.Every("CustomSounds.EnglishNote:154", 2d, $"CustomSounds.EnglishNote: returns {note} (line 154) - inputs (name={name})"); return note; }
    }

    private static void Unbind(List<string> names)
    {
        var map = (IDictionary<ConfigDefinition, ConfigEntryBase>)_config;
        foreach (string name in names)
        {
            ConfigEntry<float> entry = Bound[name];
            bool removed = map.Remove(entry.Definition);
            Bound.Remove(name);
            if (RuleLog.IsOn()) ModLog.Verbose($"CustomSounds.Unbind: '{name}' slider removed={removed}");
        }
    }
}
