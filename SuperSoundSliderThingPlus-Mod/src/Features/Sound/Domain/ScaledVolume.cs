// ScaledVolume.cs - Which volume the mod has to scale when another mod skipped the game's own volume update ...

using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     Which volume the mod has to scale. The game writes a sound's volume in every frame and the mod multiplies it
///     afterwards. Another mod may skip the game's update (FiresEasyBakeMeshes: finished portal fades and sounds more
///     than 60 m away): the source then still holds the volume the mod wrote, and multiplying it again in every frame
///     would fade the sound to silence. Pure logic: no Unity / Valheim types.
/// </summary>
internal static class ScaledVolume
{
    private const double LogSeconds = 2d;

    /// <summary>
    ///     Expected outcome: the unscaled volume. That is the volume the source has now, unless the game's update was
    ///     skipped and the source still holds what the mod wrote: then it is the unscaled volume of the last time.
    /// </summary>
    internal static float BaseOf(bool gameUpdated, float now, float lastBase, float lastWritten)
    {
        float unscaled = !gameUpdated && FloatCompare.Same(now, lastWritten) ? lastBase : now;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScaledVolume.BaseOf", LogSeconds,
                $"ScaledVolume.BaseOf: returns {unscaled} - inputs (gameUpdated={gameUpdated}, now={now}, " +
                $"lastBase={lastBase}, lastWritten={lastWritten})");
        }

        return unscaled;
    }
}
