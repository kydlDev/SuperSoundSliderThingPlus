// CustomSoundTestHooks.cs - DrakesTestLab hooks for 1.0.3: the player's own sound sliders and the list of heard ...

using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for 1.0.3: the player's own sound sliders and the list of heard sounds, through the same
///     code the config entries use.
/// </summary>
internal static class CustomSoundTestHooks
{
    /// <summary>
    ///     Writes a name into [Custom sounds] Sound names, as a player does in the text box. Returns "slider for 'name'
    ///     bound" / "Failed: ...".
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.custom.add")]
    private static string Add(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundTestHooks.Add(name={name})");
        }

        return CustomSounds.Add(name)
            ? "slider for '" + name + "' bound"
            : "Failed: '" + name + "' cannot be a slider name";
    }

    /// <summary>Takes a name out of the text box.</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.remove")]
    private static string Remove(string name)
    {
        string removeResult = CustomSounds.Remove(name)
            ? "slider for '" + name + "' removed"
            : "Failed: '" + name + "' had no slider";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CustomSoundTestHooks.Remove: returns {removeResult}");
        }

        return removeResult;
    }

    /// <summary>Sets the name's slider (percent), as a player drags it. Returns the level read back.</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.set")]
    private static string Set(string name, double value)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundTestHooks.Set(name={name}, value={value})");
        }

        ConfigEntry<float> entry = CustomSounds.EntryOf(name);
        if (entry == null)
        {
            return "Failed: no slider for '" + name + "'";
        }

        entry.Value = (float)value;
        return "level " + entry.Value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>The names that have a slider, joined by a comma ("none" when there are none).</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.names")]
    private static string Names()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("CustomSoundTestHooks.Names: called");
        }

        List<string> names = CustomSounds.Names();
        return names.Count == 0 ? "none" : string.Join(",", names.ToArray());
    }

    /// <summary>Does the config file's [Custom sounds] section hold an entry named like this right now?</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.hasEntry")]
    private static bool HasEntry(string name)
    {
        bool hasEntryResult = CustomSounds.EntryOf(name) != null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CustomSoundTestHooks.HasEntry: returns {hasEntryResult}");
        }

        return hasEntryResult;
    }

    /// <summary>The factor the player's sliders give a sound of this name (1 = none).</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.factor")]
    private static double Factor(string sound)
    {
        float factorResult = CustomSounds.FactorFor(CustomSoundRules.Normalise(sound));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CustomSoundTestHooks.Factor: returns {factorResult}");
        }

        return factorResult;
    }

    /// <summary>
    ///     Switches the list of heard sounds on / off ([Sound list] Log Sounds) and forgets its memory so a test starts
    ///     clean.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.list.enable")]
    private static string ListEnable(bool on)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CustomSoundTestHooks.ListEnable(on={on})");
        }

        SoundList.Restart();
        ModSettings.LogSounds.Value = on;
        return on ? "list on" : "list off";
    }

    /// <summary>How many different sounds the list holds (memory).</summary>
    [TestHook("SuperSoundSliderThingPlus.list.count")]
    private static double ListCount()
    {
        int listCountResult = SoundList.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CustomSoundTestHooks.ListCount: returns {listCountResult}");
        }

        return listCountResult;
    }

    /// <summary>Is the line ("sound: sfx_x") in the list FILE? Returns the bool.</summary>
    [TestHook("SuperSoundSliderThingPlus.list.fileHas")]
    private static bool ListFileHas(string kind, string name)
    {
        bool listFileHasResult = SoundList.FileHas(kind, name);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CustomSoundTestHooks.ListFileHas: returns {listFileHasResult}");
        }

        return listFileHasResult;
    }

    /// <summary>Is the line ("sound: sfx_x") in the list (memory)? Returns the bool.</summary>
    [TestHook("SuperSoundSliderThingPlus.list.has")]
    private static bool ListHas(string kind, string name)
    {
        bool listHasResult = SoundList.Has(kind, name);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CustomSoundTestHooks.ListHas: returns {listHasResult}");
        }

        return listHasResult;
    }
}
