// MusicExtrasRulesTests.cs - The pure rules of the music extras (1.0.4): fade curves, track names, music files

using System.IO;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// The pure rules of the music extras (1.0.4).
public class MusicExtrasRulesTests
{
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
    [TestCase(0f, 0f, 1f)] // no fade: done at once
    [TestCase(-1f, -2f, 1f)]
    public void Progress_RunsFromZeroToOne(float elapsed, float seconds, float expected)
    {
        Assert.That(MusicFadeRules.Progress(elapsed, seconds), Is.EqualTo(expected).Within(0.0001f));
    }

    [TestCase(0.25f, 0.84375f)]
    [TestCase(0.5f, 0.5f)]
    [TestCase(0.75f, 0.15625f)]
    public void LeavingFactor_IsASmoothCurve(float progress, float expected)
    {
        Assert.That(MusicFadeRules.LeavingFactor(progress), Is.EqualTo(expected).Within(0.0001f));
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

    [TestCase("boss_eikthyr", false, true, false)] // a boss fight asks the boss box
    [TestCase("boss_eikthyr", true, false, true)]
    [TestCase("CombatEventL1", true, false, false)] // a raid asks the event box
    [TestCase("CombatEventL1", false, true, true)]
    public void MayPlayOverAlways_AsksTheMatchingBox(string track, bool bossOver, bool eventOver, bool expected)
    {
        Assert.That(MusicOverlapRules.MayPlayOverAlways(track, bossOver, eventOver), Is.EqualTo(expected));
    }

    [TestCase("swamp", "swamp", null, false, true)] // the game's "stop" every frame would restart the track
    [TestCase("swamp", "swamp", "", false, true)]
    [TestCase("swamp", "boss_fader", null, true, false)] // boss music that was let in may end
    [TestCase("swamp", null, null, false, false)]
    [TestCase("swamp", "swamp", "swamp", false, false)]
    [TestCase("swamp", "swamp", "meadows", true, true)]
    [TestCase("swamp", "swamp", "boss_fader", false, true)]
    [TestCase("swamp", "swamp", "boss_fader", true, false)]
    public void HoldsLocation_KeepsTheAlwaysTrack(string always, string location, string requested, bool bossOver,
        bool expected)
    {
        Assert.That(MusicOverlapRules.HoldsLocation(always, location, requested, bossOver), Is.EqualTo(expected));
    }

    [Test]
    public void APathNoSystemAllows_IsKeptAsWritten_AndNotSupported()
    {
        Assert.That(ExternalMusicRules.ResolvePath("a\0b.ogg", "music"), Is.EqualTo("a\0b.ogg"));
        Assert.That(ExternalMusicRules.IsSupported("a\0b.ogg"), Is.False);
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
        string folder = Path.Combine(Path.GetTempPath(), "music");
        string full = Path.Combine(Path.GetTempPath(), "x", "a.ogg");
        Assert.That(ExternalMusicRules.ResolvePath("\"" + full + "\"", folder), Is.EqualTo(full));
        Assert.That(ExternalMusicRules.ResolvePath(" a.ogg ", folder),
            Is.EqualTo(Path.Combine(folder, "a.ogg")));
        Assert.That(ExternalMusicRules.ResolvePath("   ", folder), Is.Null);
        Assert.That(ExternalMusicRules.ResolvePath(null, folder), Is.Null);
    }

    [TestCase("Meadows", "meadows")]
    [TestCase("Black Forest", "blackforest")]
    [TestCase("Swamp", "swamp")]
    [TestCase("Mountain", "mountain")]
    [TestCase("Plains", "plains")]
    [TestCase("Mistlands", "mistlands")]
    [TestCase("Ashlands", "ashlands")]
    [TestCase("Deep North", "deepnorth")]
    [TestCase("Sailing", "sailing")]
    [TestCase("Sailing (Ashlands)", "sailing_ashlands")]
    [TestCase("Home", "home")]
    [TestCase("Black Forest camps", "location_forest")]
    [TestCase("Trader Haldor", "location_haldor")]
    [TestCase("Black Forest crypts", "forestcrypt")]
    [TestCase("Black Forest crypts (Hildir)", "forestcrypthildir")]
    [TestCase("Frost caves", "frostcaves")]
    [TestCase("Frost caves (Hildir)", "frostcaveshildir")]
    [TestCase("Plains tower", "plainstower")]
    [TestCase("Mistlands Dvergr tower", "location_dvergrtower")]
    [TestCase("Mistlands Dvergr excavation", "location_dvergrexc")]
    [TestCase("Ashlands ruins and fortresses", "location_ashlands_ruins")]
    [TestCase("Deep North memorial site", "location_deepnorth_memorialsite")]
    [TestCase("Deep North timber hall village", "location_deepnorth_timberhallvillage")]
    [TestCase("Deep North Morkhalla", "deepnorth_morkhalla")]
    [TestCase("Deep North winding tunnels", "deepnorth_windingtunnels")]
    [TestCase("  sailing (ashlands) ", "sailing_ashlands")]
    [TestCase("", null)]
    [TestCase("nothing", null)]
    [TestCase(null, null)]
    public void TrackFor_MapsTheShownNameToTheGameTrack(string label, string expected)
    {
        Assert.That(MusicNameRules.TrackFor(label), Is.EqualTo(expected));
    }

    [Test]
    public void InGame_FindsTheGamesOwnSpelling_OrNull()
    {
        string[] all = new[] { "Meadows", "combat" };
        Assert.That(MusicNameRules.InGame("meadows", all), Is.EqualTo("Meadows"));
        Assert.That(MusicNameRules.InGame("swamp", all), Is.Null);
        Assert.That(MusicNameRules.InGame(null, all), Is.Null);
        Assert.That(MusicNameRules.InGame("meadows", null), Is.Null);
    }

    [Test]
    public void Entries_AreUnique_AndOfferNoBossFightOrEventTrack()
    {
        string[] labels = MusicNameRules.Labels();
        Assert.That(labels, Has.Length.EqualTo(25));
        Assert.That(labels, Is.Unique);
        foreach (string[] entry in MusicNameRules.Entries)
        {
            Assert.That(entry[1], Does.Not.StartWith("boss"));
            Assert.That(entry[1], Does.Not.Contain("combat"));
        }

        Assert.That(MusicNameRules.TrackFor("Sailing"), Is.EqualTo("sailing"));
        Assert.That(MusicNameRules.TrackFor("Sailing (Ashlands)"), Is.EqualTo("sailing_ashlands"));
    }
}
