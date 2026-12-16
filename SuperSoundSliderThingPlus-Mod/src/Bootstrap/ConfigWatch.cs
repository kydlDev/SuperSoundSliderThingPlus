// ConfigWatch.cs - SuperSoundSliderThingPlus: holds the config file watcher (KydlCore ConfigReloader) for the plugin.

using BepInEx.Configuration;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Bootstrap;

/// <summary>
///     Holds the config file watcher of the plugin: started in Awake, ticked in Update, released in OnDestroy. The
///     plugin itself owns no disposable object this way.
/// </summary>
internal static class ConfigWatch
{
    private const double LogEverySeconds = 2d;
    private static ConfigReloader _watcher;

    /// <summary>Is a watcher running?</summary>
    internal static bool Running => _watcher != null;

    /// <summary>Starts watching the config file. Expected outcome: true when a watcher runs afterwards.</summary>
    internal static bool Start(ConfigFile config)
    {
        _watcher = new ConfigReloader(config);
        bool started = _watcher != null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ConfigWatch.Start(config={config}): returns {started}");
        }

        return started;
    }

    /// <summary>One tick of the watcher (picks up a changed config file). Does nothing without a watcher.</summary>
    internal static void Tick()
    {
        if (_watcher != null)
        {
            _watcher.Tick();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ConfigWatch.Tick", LogEverySeconds, $"ConfigWatch.Tick: watcher running={_watcher != null}");
        }
    }

    /// <summary>Releases the watcher. Expected outcome: true when no watcher runs afterwards.</summary>
    internal static bool Stop()
    {
        if (_watcher != null)
        {
            _watcher.Dispose();
            _watcher = null;
        }

        bool stopped = _watcher == null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ConfigWatch.Stop: returns {stopped}");
        }

        return stopped;
    }
}
