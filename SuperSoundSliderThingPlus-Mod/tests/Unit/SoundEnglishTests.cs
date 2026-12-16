// SoundEnglishTests.cs - / The English name of a sound: hand-written for known sounds, made from the name for ...

using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// The English name of a sound: hand-written for known sounds, made from the name for the rest.
public class SoundEnglishTests
{
    [TestCase("sfx", "Creature sound (for example a hen)")]
    [TestCase("randomambientbase", "Random ambient sound (wind, birds, insects)")]
    [TestCase("fx_hen_love", "Chicken in love (hen)")]
    [TestCase("fx_chicken_pet", "Chicken petted")]
    [TestCase("fx_chicken_lay_egg", "Chicken lays an egg")]
    [TestCase("fx_chicken_birth", "Chicken hatches")]
    [TestCase("sfx_chicken_idle_vocal", "Chicken clucking")]
    [TestCase("sfx_chicken_idle_wingflap", "Chicken flapping its wings")]
    [TestCase("sfx_wolf_haul", "Wolf howl")]
    [TestCase("sfx_wolf_love", "Wolf in love (taming)")]
    [TestCase("sfx_wolf_birth", "Wolf pup born")]
    [TestCase("sfx_boar_love", "Boar in love")]
    [TestCase("vfx_lox_love", "Lox in love")]
    [TestCase("sfx_fire_loop", "Fire burning")]
    [TestCase("sfx_shieldgenerator_powered_loop", "Shield generator humming")]
    [TestCase("sfx_shieldgenerator_lowfuel_loop", "Shield generator low on fuel")]
    [TestCase("sfx_shieldgenerator_wall_loop", "Shield generator wall humming")]
    [TestCase("amb_wind_loop", "Wind loop")]
    [TestCase("fx_boom", "Boom")]
    [TestCase("sfx_vfx_boom", "Vfx boom")]
    [TestCase("a/", "A/")]
    [TestCase("/x", "X")]
    [TestCase("_", "_")]
    [TestCase("sfx_chicken_eat", "Chicken eat")]
    [TestCase("fx_hen_love", "Chicken in love (hen)")]
    [TestCase("sfx_wolf_alerted", "Wolf alerted")]
    [TestCase("vfx_boar_hit", "Boar hit")]
    [TestCase("sfx/hen/sfx_chicken_eat", "Chicken eat")]
    [TestCase("tick", "Tick")]
    [TestCase("sfx_", "Sfx")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Of_GivesAReadableName(string sound, string expected)
    {
        Assert.That(SoundEnglish.Of(sound), Is.EqualTo(expected));
    }

    [Test]
    public void Spaces_CountAsUnderscores_WhenMatching()
    {
        Assert.That(CustomSoundRules.BestMatch(new[] { "wolf alerted" }, "sfx_wolf_alerted"), Is.EqualTo(0));
    }
}
