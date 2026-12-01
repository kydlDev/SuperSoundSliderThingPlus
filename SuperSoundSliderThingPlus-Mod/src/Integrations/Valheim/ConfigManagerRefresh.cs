using System;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Integrations.Valheim;

/// <summary>
/// Makes the F1 configuration manager (BepInEx ConfigurationManager / the Valheim one / shudnal's) list a slider that was added or removed while its window is open.
/// The manager keeps its own copy of every plugin's entries and only rebuilds it when it is opened, so a new [Custom sounds] slider would stay invisible until it is
/// closed and opened again. The manager's own BuildSettingList method rebuilds the copy (the way Jotunn's ConfigManagerUtils does, without a hard dependency).
/// </summary>
internal static class ConfigManagerRefresh
{
    private static readonly string[] Guids = { "com.bepis.bepinex.configurationmanager", "_shudnal.ConfigurationManager" };

    /// <summary>Asks the installed configuration manager to rebuild its list. Expected outcome: true when a manager was found and rebuilt (false when none is installed or it failed).</summary>
    internal static bool Rebuild()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ConfigManagerRefresh.Rebuild(): looking for the configuration manager among {Guids.Length} known GUID(s), {Chainloader.PluginInfos.Count} plugin(s) loaded");
        foreach (string guid in Guids)
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(guid, out info) || info.Instance == null) continue;
            MethodInfo build = info.Instance.GetType().GetMethod("BuildSettingList", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (build == null)
            {
                ModLog.Warn("ConfigManagerRefresh: " + guid + " has no BuildSettingList method, its list is not refreshed");
                { if (RuleLog.IsOn()) ModLog.Verbose("ConfigManagerRefresh.Rebuild: returns false (no BuildSettingList in " + guid + ")"); return false; }
            }
            try
            {
                build.Invoke(info.Instance, null);
                { if (RuleLog.IsOn()) ModLog.Verbose("ConfigManagerRefresh.Rebuild: returns true (" + guid + " rebuilt its list)"); return true; }
            }
            catch (TargetInvocationException e)
            {
                ModLog.Warn("ConfigManagerRefresh: " + guid + " BuildSettingList failed (" + e.InnerException?.GetType().Name + ": " + e.InnerException?.Message + "), its list is not refreshed");
                { if (RuleLog.IsOn()) ModLog.Verbose("ConfigManagerRefresh.Rebuild: returns false (" + guid + " threw " + e.InnerException?.GetType().Name + ")"); return false; }
            }
        }
        { if (RuleLog.IsOn()) ModLog.Verbose($"ConfigManagerRefresh.Rebuild: returns false (line 44) - no configuration manager among {Chainloader.PluginInfos.Count} loaded plugin(s)"); return false; }
    }
}
