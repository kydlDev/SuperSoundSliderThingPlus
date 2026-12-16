// MusicOverlapRulesTests.cs - / POI music (1.0.3): which point of interest may start its track

using System;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// POI music (1.0.3): which point of interest may start its track.
public class MusicOverlapRulesTests
{
    private const float None = MusicOverlapRules.NoOther;

    private static MusicOverlapMode Mode(string name)
    {
        return (MusicOverlapMode)Enum.Parse(typeof(MusicOverlapMode), name);
    }

    [TestCase("Closest", 10f, None, true)] // alone
    [TestCase("Closest", 10f, 25f, true)] // the nearest
    [TestCase("Closest", 25f, 10f, false)] // another one is nearer
    [TestCase("Closest", 10f, 10f, true)] // a tie goes to the one that asks
    [TestCase("Both", 25f, 10f, true)]
    [TestCase("Both", 10f, None, true)]
    public void Distance_DecidesInClosestMode_NeverInBothMode(string mode, float own, float other, bool expected)
    {
        Assert.That(MusicOverlapRules.Allow(Mode(mode), false, false, own, other), Is.EqualTo(expected));
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public void KeepPlaying_LetsNothingInterrupt(bool otherPlaying, bool expected)
    {
        Assert.That(MusicOverlapRules.Allow(MusicOverlapMode.KeepPlaying, false, otherPlaying, 50f, 1f),
            Is.EqualTo(expected));
    }

    [Test]
    public void KeepPlaying_IgnoresDistance()
    {
        Assert.That(MusicOverlapRules.Allow(MusicOverlapMode.KeepPlaying, false, false, 50f, 1f), Is.True);
        Assert.That(MusicOverlapRules.Allow(MusicOverlapMode.Closest, false, true, 1f, None), Is.True,
            "another track playing does not matter in Closest mode");
    }

    [TestCase("Closest")]
    [TestCase("KeepPlaying")]
    [TestCase("Both")]
    public void BossMusic_AlwaysWins(string mode)
    {
        Assert.That(MusicOverlapRules.Allow(Mode(mode), true, false, 1f, None), Is.False);
    }

    [TestCase("boss_eikthyr", true)]
    [TestCase("Boss_Moder", true)]
    [TestCase("location_forest", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsBossTrack_ReadsTheGamesTrackName(string name, bool expected)
    {
        Assert.That(MusicOverlapRules.IsBossTrack(name), Is.EqualTo(expected));
    }
}
