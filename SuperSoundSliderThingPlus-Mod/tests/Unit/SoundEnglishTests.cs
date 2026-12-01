using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// The English name of a sound: hand-written for known sounds, made from the name for the rest.
public class SoundEnglishTests
{
    [TestCase("sfx_wolf_haul", "Wolf howl")]
    [TestCase("fx_hen_love", "Chicken in love (hen)")]
    [TestCase("sfx_wolf_alerted", "Wolf alerted")]
    [TestCase("vfx_boar_hit", "Boar hit")]
    [TestCase("sfx/hen/sfx_chicken_eat", "Chicken eat")]
    [TestCase("tick", "Tick")]
    [TestCase("sfx_", "Sfx")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Of_GivesAReadableName(string sound, string expected)
        => Assert.That(SoundEnglish.Of(sound), Is.EqualTo(expected));

    [Test]
    public void Spaces_CountAsUnderscores_WhenMatching()
        => Assert.That(CustomSoundRules.BestMatch(new[] { "wolf alerted" }, "sfx_wolf_alerted"), Is.EqualTo(0));
}
