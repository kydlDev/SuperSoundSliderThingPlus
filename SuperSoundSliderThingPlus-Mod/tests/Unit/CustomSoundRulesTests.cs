// CustomSoundRulesTests.cs - / The player's own sound sliders (1.0.3): names, list text and matching

using System.Linq;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// The player's own sound sliders (1.0.3): names, list text and matching.
public class CustomSoundRulesTests
{
    [TestCase("SFX_Wolf_Howl(Clone)", "sfx_wolf_howl")]
    [TestCase("  Fire  ", "fire")]
    [TestCase(null, "")]
    public void Normalise_DropsCloneAndCase(string name, string expected)
    {
        Assert.That(CustomSoundRules.Normalise(name), Is.EqualTo(expected));
    }

    [TestCase("sfx_fire", true)]
    [TestCase("ab", true)]
    [TestCase("a", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    [TestCase("sound names", false)]
    [TestCase("bad=name", false)]
    [TestCase("bad[name", false)]
    [TestCase("bad]name", false)]
    [TestCase("bad\"name", false)]
    [TestCase("bad'name", false)]
    [TestCase("bad\\name", false)]
    [TestCase("bad\tname", false)]
    public void IsValid_RefusesWhatTheConfigFileCannotKeep(string name, bool expected)
    {
        Assert.That(CustomSoundRules.IsValid(name), Is.EqualTo(expected));
    }

    [Test]
    public void IsValid_AcceptsTheLongestAndRefusesOneLonger()
    {
        Assert.That(CustomSoundRules.IsValid(new string('a', CustomSoundRules.MaxLength)), Is.True);
        Assert.That(CustomSoundRules.IsValid(new string('a', CustomSoundRules.MaxLength + 1)), Is.False);
    }

    [Test]
    public void ParseList_KeepsUsableNamesOnceInTheOrderWritten()
    {
        Assert.That(CustomSoundRules.ParseList(" Sfx_Fire, sfx_wolf_howl;SFX_FIRE(Clone), x, bad=name ,,Sound Names"),
            Is.EqualTo(new[] { "sfx_fire", "sfx_wolf_howl" }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void ParseList_OfNothingIsEmpty(string text)
    {
        Assert.That(CustomSoundRules.ParseList(text), Is.Empty);
    }

    [Test]
    public void ParseList_StopsAtTheMaximum()
    {
        string text = string.Join(",", Enumerable.Range(0, CustomSoundRules.MaxNames + 5).Select(i => "sound" + i));
        Assert.That(CustomSoundRules.ParseList(text), Has.Count.EqualTo(CustomSoundRules.MaxNames));
    }

    [Test]
    public void AddName_AppendsAndRewritesTheList()
    {
        Assert.That(CustomSoundRules.AddName("sfx_fire", "SFX_Wolf_Howl(Clone)"),
            Is.EqualTo("sfx_fire, sfx_wolf_howl"));
        Assert.That(CustomSoundRules.AddName("", "sfx_fire"), Is.EqualTo("sfx_fire"));
        Assert.That(CustomSoundRules.AddName(null, "sfx_fire"), Is.EqualTo("sfx_fire"));
    }

    [Test]
    public void AddName_LeavesTheTextAloneForAKnownOrUnusableName()
    {
        Assert.That(CustomSoundRules.AddName("sfx_fire", "SFX_FIRE"), Is.EqualTo("sfx_fire"));
        Assert.That(CustomSoundRules.AddName("sfx_fire", "x"), Is.EqualTo("sfx_fire"));
        Assert.That(CustomSoundRules.AddName(null, "x"), Is.EqualTo(string.Empty));
    }

    [Test]
    public void AddName_RefusesAFullList()
    {
        string full = string.Join(", ", Enumerable.Range(0, CustomSoundRules.MaxNames).Select(i => "sound" + i));
        Assert.That(CustomSoundRules.AddName(full, "one_more"), Is.EqualTo(full));
    }

    [Test]
    public void RemoveName_TakesTheNameOut()
    {
        Assert.That(CustomSoundRules.RemoveName("sfx_fire, sfx_wolf_howl", "SFX_FIRE"), Is.EqualTo("sfx_wolf_howl"));
        Assert.That(CustomSoundRules.RemoveName("sfx_fire", "sfx_fire"), Is.EqualTo(string.Empty));
        Assert.That(CustomSoundRules.RemoveName("sfx_fire", "other"), Is.EqualTo("sfx_fire"));
        Assert.That(CustomSoundRules.RemoveName(null, "other"), Is.EqualTo(string.Empty));
    }

    [Test]
    public void BestMatch_TheLongestContainedNameWins()
    {
        string[] names = new[] { "wolf", "sfx_wolf_howl", "fire" };
        Assert.That(CustomSoundRules.BestMatch(names, "sfx_wolf_howl_loud"), Is.EqualTo(1));
        Assert.That(CustomSoundRules.BestMatch(names, "sfx_wolf_alerted"), Is.EqualTo(0));
        Assert.That(CustomSoundRules.BestMatch(names, "sfx_campfire"), Is.EqualTo(2));
    }

    [Test]
    public void BestMatch_FindsNothingWhenNothingFits()
    {
        Assert.That(CustomSoundRules.BestMatch(new[] { "wolf" }, "sfx_boar"), Is.EqualTo(-1));
        Assert.That(CustomSoundRules.BestMatch(new[] { "wolf" }, ""), Is.EqualTo(-1));
        Assert.That(CustomSoundRules.BestMatch(new[] { "wolf" }, null), Is.EqualTo(-1));
        Assert.That(CustomSoundRules.BestMatch(null, "sfx_wolf"), Is.EqualTo(-1));
        Assert.That(CustomSoundRules.BestMatch(new[] { "", null, "wolf" }, "sfx_wolf"), Is.EqualTo(2));
    }

    [TestCase(0f, 1f)]
    [TestCase(50f, 0.5f)]
    [TestCase(100f, 0f)]
    [TestCase(150f, 0f)]
    [TestCase(float.NaN, 1f)]
    public void Factor_IsOneMinusTheMuteLevel(float mute, float expected)
    {
        Assert.That(CustomSoundRules.Factor(mute), Is.EqualTo(expected).Within(0.0001f));
    }
}
