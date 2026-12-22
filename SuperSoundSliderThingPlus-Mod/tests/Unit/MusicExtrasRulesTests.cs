// MusicExtrasRulesTests.cs - The pure rules of the music extras (1.1.0): fade curves, track names, music files

using System.Collections.Generic;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// The pure rules of the music extras (1.1.0).
public class MusicExtrasRulesTests
{
    private static readonly IReadOnlyList<string> Tracks = new[]
    {
        "meadows", "forest", "sailing", "boss_bonemass", "sunken crypt", "crypt_big", "trader"
    };

    [TestCase(-3, 0)]
    [TestCase(0, 0)]
    [TestCase(4, 4)]
    [TestCase(6, 6)]
    [TestCase(9, 6)]
    public void ClampSeconds_StaysInZeroToSix(int given, int expected)
    {
        Assert.That(MusicFadeRules.ClampSeconds(given), Is.EqualTo(expected));
    }

    [TestCase(0f, 4f, 0f)]
    [TestCase(2f, 4f, 0.5f)]
    [TestCase(4f, 4f, 1f)]
    [TestCase(9f, 4f, 1f)]
    [TestCase(-1f, 4f, 0f)]
    [TestCase(1f, 0f, 1f)]
    public void Progress_RunsFromZeroToOne(float elapsed, float seconds, float expected)
    {
        Assert.That(MusicFadeRules.Progress(elapsed, seconds), Is.EqualTo(expected).Within(0.0001f));
    }

    [Test]
    public void LeavingFactor_FallsFromOneToZero_AndNeverRises()
    {
        float last = MusicFadeRules.LeavingFactor(0f);
        Assert.That(last, Is.EqualTo(1f).Within(0.0001f));
        for (float p = 0.1f; p <= 1.0001f; p += 0.1f)
        {
            float now = MusicFadeRules.LeavingFactor(p);
            Assert.That(now, Is.LessThanOrEqualTo(last));
            last = now;
        }

        Assert.That(MusicFadeRules.LeavingFactor(1f), Is.EqualTo(0f).Within(0.0001f));
    }

    [TestCase(0, true, "a", "b", false)] // fade off
    [TestCase(3, false, "a", "b", false)] // nothing audible
    [TestCase(3, true, "a", "a", false)] // same track
    [TestCase(3, true, "a", "b", true)]
    [TestCase(3, true, null, "b", true)]
    public void ShouldCrossfade_OnlyBetweenTwoDifferentAudibleTracks(int seconds, bool playing, string current,
        string next, bool expected)
    {
        Assert.That(MusicFadeRules.ShouldCrossfade(seconds, playing, current, next), Is.EqualTo(expected));
    }

    [TestCase("Black Forest", "blackforest")]
    [TestCase("boss_Bonemass-2", "bossbonemass2")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Normalize_KeepsLettersAndDigits(string text, string expected)
    {
        Assert.That(MusicNameRules.Normalize(text), Is.EqualTo(expected));
    }

    [TestCase("Meadows", "meadows")]
    [TestCase("sunken_crypt", "sunken crypt")]
    [TestCase("crypt", "crypt_big")] // shortest name that holds the word
    [TestCase("trad", "trader")]
    [TestCase("bone", null)] // a boss track is not taken by a word
    [TestCase("boss_bonemass", "boss_bonemass")] // but by its full name
    [TestCase("nothing like it", null)]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void Resolve_FindsTheTrackTheWordMeans(string wanted, string expected)
    {
        Assert.That(MusicNameRules.Resolve(wanted, Tracks), Is.EqualTo(expected));
    }

    [Test]
    public void Resolve_WithoutATrackList_GivesNull()
    {
        Assert.That(MusicNameRules.Resolve("meadows", null), Is.Null);
        Assert.That(MusicNameRules.Resolve("meadows", new List<string>()), Is.Null);
    }

    [TestCase("song.wav", true)]
    [TestCase("C:\\Music\\Song.OGG", true)]
    [TestCase("a.mp3 ", true)]
    [TestCase("song.flac", false)]
    [TestCase("song", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsSupported_AcceptsWavOggMp3(string path, bool expected)
    {
        Assert.That(ExternalMusicRules.IsSupported(path), Is.EqualTo(expected));
    }

    [Test]
    public void ResolvePath_KeepsFullPaths_AndPutsBareNamesInTheMusicFolder()
    {
        string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "music");
        string full = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "x", "a.ogg");
        Assert.That(ExternalMusicRules.ResolvePath("\"" + full + "\"", folder), Is.EqualTo(full));
        Assert.That(ExternalMusicRules.ResolvePath(" a.ogg ", folder),
            Is.EqualTo(System.IO.Path.Combine(folder, "a.ogg")));
        Assert.That(ExternalMusicRules.ResolvePath("   ", folder), Is.Null);
        Assert.That(ExternalMusicRules.ResolvePath(null, folder), Is.Null);
    }

    [Test]
    public void Available_KeepsOnlyTheChoicesTheGameHas_InChoiceOrder()
    {
        var all = new[] { "trader", "Sailing", "meadows", "boss_eikthyr", "combat", "morning", "frostcaves" };
        Assert.That(MusicNameRules.Available(all), Is.EqualTo(new[] { "meadows", "sailing", "frostcaves" }));
        Assert.That(MusicNameRules.Available(null), Is.Empty);
    }

    [Test]
    public void Choices_HaveNoBossFightEventOrStartTracks()
    {
        foreach (string choice in MusicNameRules.Choices)
        {
            Assert.That(choice, Does.Not.StartWith("boss"));
            Assert.That(choice, Does.Not.Contain("combat"));
        }

        Assert.That(MusicNameRules.Choices, Does.Contain("sailing"));
        Assert.That(MusicNameRules.Choices, Does.Contain("sailing_ashlands"));
        Assert.That(MusicNameRules.Choices, Does.Contain("meadows"));
        Assert.That(MusicNameRules.Choices, Is.Unique);
    }
}