using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Music.Domain;

/// <summary>
/// Pure decision for POI music (1.0.3): may the POI that asks for a track start it now? The game lets every point of interest set the
/// location music, so two POIs close together interrupt each other and the tracks play on top of each other. No Unity / Valheim types and no ModLog.
/// </summary>
internal static class MusicOverlapRules
{
    /// <summary>The distance used when there is no other POI to compare with.</summary>
    internal const float NoOther = float.PositiveInfinity;

    /// <summary>
    /// Expected outcome: true = the request goes through. A boss track (or event music) always wins over POI music, whatever the mode.
    /// <paramref name="otherPoiPlaying"/> = a DIFFERENT POI track is playing right now; <paramref name="ownDistance"/> / <paramref name="nearestOtherDistance"/> in metres
    /// (<see cref="NoOther"/> when there is no other POI inside its range).
    /// </summary>
    internal static bool Allow(MusicOverlapMode mode, bool bossMusicActive, bool otherPoiPlaying, float ownDistance, float nearestOtherDistance)
    {
        if (RuleLog.IsOn()) RuleLog.Every("MusicOverlapRules.Allow", 2d, $"MusicOverlapRules.Allow(mode={mode}, boss={bossMusicActive}, otherPlaying={otherPoiPlaying}, own={ownDistance}m, nearestOther={nearestOtherDistance}m)");
        if (bossMusicActive) return false;
        switch (mode)
        {
            case MusicOverlapMode.Both: { if (RuleLog.IsOn()) RuleLog.Verbose($"MusicOverlapRules.Allow: returns true (line 25) - inputs (mode={mode}, bossMusicActive={bossMusicActive}, otherPoiPlaying={otherPoiPlaying}, ownDistance={ownDistance}, nearestOtherDistance={nearestOtherDistance})"); return true; }
            case MusicOverlapMode.KeepPlaying: { var returnedAt26 = !otherPoiPlaying; if (RuleLog.IsOn()) RuleLog.Verbose($"MusicOverlapRules.Allow: returns {returnedAt26} (line 26)"); return returnedAt26; }
            default: { var returnedAt27 = !(nearestOtherDistance < ownDistance); if (RuleLog.IsOn()) RuleLog.Verbose($"MusicOverlapRules.Allow: returns {returnedAt27} (line 27)"); return returnedAt27; }   // Closest: a tie goes to the one that asks
        }
    }

    /// <summary>Is the name a boss track (the game names them "boss_..."; case does not matter)? Null / empty = no.</summary>
    internal static bool IsBossTrack(string trackName)
        => !string.IsNullOrEmpty(trackName) && trackName.IndexOf("boss", System.StringComparison.OrdinalIgnoreCase) >= 0;
}
