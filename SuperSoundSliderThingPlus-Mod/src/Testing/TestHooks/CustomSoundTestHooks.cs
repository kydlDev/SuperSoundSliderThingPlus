using BepInEx.Configuration;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>DrakesTestLab hooks for 1.0.3: the player's own sound sliders and the list of heard sounds, through the same code the config entries use.</summary>
internal static class CustomSoundTestHooks
{
    /// <summary>Writes a name into [Custom sounds] Sound names, as a player does in the text box. Returns "slider for 'name' bound" / "Failed: ...".</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.add")]
    static string Add(string name)
    {
        return CustomSounds.Add(name) ? "slider for '" + name + "' bound" : "Failed: '" + name + "' cannot be a slider name";
    }

    /// <summary>Takes a name out of the text box.</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.remove")]
    static string Remove(string name)
    {
        return CustomSounds.Remove(name) ? "slider for '" + name + "' removed" : "Failed: '" + name + "' had no slider";
    }

    /// <summary>Sets the name's slider (percent), as a player drags it. Returns the level read back.</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.set")]
    static string Set(string name, double value)
    {
        ConfigEntry<float> entry = CustomSounds.EntryOf(name);
        if (entry == null) return "Failed: no slider for '" + name + "'";
        entry.Value = (float)value;
        return "level " + entry.Value.ToString("0.##");
    }

    /// <summary>The names that have a slider, joined by a comma ("none" when there are none).</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.names")]
    static string Names()
    {
        var names = CustomSounds.Names();
        return names.Count == 0 ? "none" : string.Join(",", names.ToArray());
    }

    /// <summary>Does the config file's [Custom sounds] section hold an entry named like this right now?</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.hasEntry")]
    static bool HasEntry(string name)
    {
        return CustomSounds.EntryOf(name) != null;
    }

    /// <summary>The factor the player's sliders give a sound of this name (1 = none).</summary>
    [TestHook("SuperSoundSliderThingPlus.custom.factor")]
    static double Factor(string sound)
    {
        return CustomSounds.FactorFor(Features.Sound.Domain.CustomSoundRules.Normalise(sound));
    }

    /// <summary>Switches the list of heard sounds on / off ([Sound list] Log Sounds) and forgets its memory so a test starts clean.</summary>
    [TestHook("SuperSoundSliderThingPlus.list.enable")]
    static string ListEnable(bool on)
    {
        SoundList.Restart();
        ModSettings.LogSounds.Value = on;
        return on ? "list on" : "list off";
    }

    /// <summary>How many different sounds the list holds (memory).</summary>
    [TestHook("SuperSoundSliderThingPlus.list.count")]
    static double ListCount()
    {
        return SoundList.Count;
    }

    /// <summary>Is the line ("sound: sfx_x") in the list FILE? Returns the bool.</summary>
    [TestHook("SuperSoundSliderThingPlus.list.fileHas")]
    static bool ListFileHas(string kind, string name)
    {
        return SoundList.FileHas(kind, name);
    }

    /// <summary>Is the line ("sound: sfx_x") in the list (memory)? Returns the bool.</summary>
    [TestHook("SuperSoundSliderThingPlus.list.has")]
    static bool ListHas(string kind, string name)
    {
        return SoundList.Has(kind, name);
    }
}
