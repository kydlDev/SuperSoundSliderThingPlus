// MusicFeature.cs - The POI music feature adapter (1.0.3): the Harmony patches in Integrations/Harmony act ...

using KydlCore.Common;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Music.Infrastructure;

/// <summary>
///     The POI music feature adapter (1.0.3): the Harmony patches in Integrations/Harmony act only while it runs. Gate:
///     Enable Mod AND [General] Enable POI Music Adjustments, read at call time, so a change applies at once (the
///     FeatureRegistry starts / stops it on every config change).
/// </summary>
internal sealed class MusicFeature : IFeature
{
    internal const string FeatureId = "music";

    /// <summary>True between Start and Stop.</summary>
    internal static bool Running { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabledResult = ModSettings.PoiMusicOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusicFeature.IsEnabled: returns {isEnabledResult}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        Running = true;
        ModLog.State("poi music feature", "stopped", "started",
            "mode " + (ModSettings.PoiOverlap != null ? ModSettings.PoiOverlap.Value.ToString() : "<unbound>"));
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        PoiMusic.Caller = null;
        ModLog.State("poi music feature", "started", "stopped", "POI music follows the game's own behaviour");
        return !Running;
    }
}
