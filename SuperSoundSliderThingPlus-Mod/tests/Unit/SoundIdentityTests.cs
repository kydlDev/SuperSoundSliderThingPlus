// SoundIdentityTests.cs - / What a sound is called: a specific name stays, a generic one (SFX, ...

using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// What a sound is called: a specific name stays, a generic one (SFX, RandomAmbientBase) is widened with its owner and
/// clip.
public class SoundIdentityTests
{
    [TestCase("sfx_wolf_howl(Clone)", "Wolf(Clone)", "howl", "sfx_wolf_howl")]
    [TestCase("SFX", "Hen(Clone)", "hen_cluck", "sfx/hen/hen_cluck")]
    [TestCase("SFX", "Hen(Clone)", "", "sfx/hen")]
    [TestCase("RandomAmbientBase(Clone)", "RandomAmbientBase(Clone)", "wind_gust_01", "randomambientbase/wind_gust_01")]
    [TestCase("SFX", "SFX", "tick", "sfx/tick")]
    [TestCase("SFX", "Bird, Big", "a,b;c", "sfx/bird_ big/a_b_c")]
    [TestCase("SFX", "Audio", "x", "sfx/x")]
    [TestCase("SFX", "Chicken", "x", "sfx/chicken/x")]
    [TestCase("SFX", null, null, "sfx")]
    public void Make_WidensOnlyGenericNames(string obj, string root, string clip, string expected)
    {
        Assert.That(SoundIdentity.Make(obj, root, clip), Is.EqualTo(expected));
    }

    [TestCase("sfx", true)]
    [TestCase("randomambientbase", true)]
    [TestCase("audio", true)]
    [TestCase("sound", true)]
    [TestCase("audiosource", true)]
    [TestCase("gameobject", true)]
    [TestCase("", true)]
    [TestCase(null, true)]
    [TestCase("sfx_fire", false)]
    public void IsGeneric_KnowsTheGenericNames(string name, bool expected)
    {
        Assert.That(SoundIdentity.IsGeneric(name), Is.EqualTo(expected));
    }

    [Test]
    public void WidenedName_IsAValidSliderName_AndMatchesItsParts()
    {
        string name = SoundIdentity.Make("SFX", "Hen(Clone)", "hen_cluck");
        Assert.That(CustomSoundRules.IsValid(name), Is.True);
        Assert.That(CustomSoundRules.BestMatch(new[] { "hen_cluck" }, name), Is.EqualTo(0));
        Assert.That(CustomSoundRules.BestMatch(new[] { "sfx/hen" }, name), Is.EqualTo(0));
    }
}
