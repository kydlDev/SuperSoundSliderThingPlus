// MusicOverlapMode.cs - What happens when the player stands in the range of two points of interest (POI) that ...

namespace SuperSoundSliderThingPlus.Features.Music.Domain;

/// <summary>
///     What happens when the player stands in the range of two points of interest (POI) that both want to play their
///     own music.
/// </summary>
internal enum MusicOverlapMode
{
    /// <summary>Only the POI whose centre is nearest to the player plays; the other waits (default).</summary>
    Closest,

    /// <summary>The POI track that is playing is played to its end; a second POI cannot interrupt it.</summary>
    KeepPlaying,

    /// <summary>The game's own behaviour: every POI may start its music, the tracks overlap.</summary>
    Both
}
