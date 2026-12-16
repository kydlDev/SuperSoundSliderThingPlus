// SoundSlider.cs - The sliders of the sound page: the master, the music and one per . All of them are

namespace SuperSoundSliderThingPlus.Features.Sound.Domain;

/// <summary>
///     The sliders of the sound page: the master, the music and one per <see cref="SoundCategory" />. All of them are
///     mute levels (D-011).
/// </summary>
internal enum SoundSlider
{
    Master,
    Effects,
    Weather,
    WolfPup,
    ShieldGenerator,
    ChickenLove,
    Portal,
    Music
}
