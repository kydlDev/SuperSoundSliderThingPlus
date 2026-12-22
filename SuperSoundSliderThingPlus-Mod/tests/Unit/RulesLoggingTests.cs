// RulesLoggingTests.cs - checks that every sound and music rule writes its debug lines, also when it returns early.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Music.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// <summary>
///     PROJECT_RULES 8: with debug logging on, every rule says what it got and what it returns. The other unit tests
///     run with RuleLog unconnected; these connect a sink and read the lines back. RuleLog writes a key at most once
///     every 2 s, so every case starts with an empty list of written keys.
/// </summary>
[TestFixture]
public class RulesLoggingTests
{
    [SetUp]
    public void ConnectLog()
    {
        _lines.Clear();
        ((IDictionary)typeof(RuleLog).GetField("LastWritten", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null)).Clear();
        RuleLog.Sink = _lines.Add;
        RuleLog.DebugOn = () => true;
    }

    [TearDown]
    public void DisconnectLog()
    {
        RuleLog.Sink = null;
        RuleLog.DebugOn = null;
    }

    private readonly List<string> _lines = new();

    private static IEnumerable<TestCaseData> Rules()
    {
        yield return Case("ExternalMusicRules.IsSupported", () => ExternalMusicRules.IsSupported("a.ogg"));
        yield return Case("ExternalMusicRules.ResolvePath", () => ExternalMusicRules.ResolvePath("a.ogg", "music"));
        yield return Case("MusicFadeRules.ClampSeconds", () => MusicFadeRules.ClampSeconds(9));
        yield return Case("MusicFadeRules.Progress", () => MusicFadeRules.Progress(1f, 4f));
        yield return Case("MusicFadeRules.LeavingFactor", () => MusicFadeRules.LeavingFactor(0.5f));
        yield return Case("MusicFadeRules.ShouldCrossfade", () => MusicFadeRules.ShouldCrossfade(3, true, "a", "b"));
        yield return Case("MusicNameRules.Labels", () => MusicNameRules.Labels());
        yield return Case("MusicNameRules.TrackFor", () => MusicNameRules.TrackFor("Swamp"));
        yield return Case("MusicNameRules.InGame", () => MusicNameRules.InGame("swamp", new[] { "swamp" }));
        yield return Case("MusicOverlapRules.IsBossTrack", () => MusicOverlapRules.IsBossTrack("boss_fader"));
        yield return Case("MusicOverlapRules.MayPlayOverAlways",
            () => MusicOverlapRules.MayPlayOverAlways("CombatEventL1", false, true));
        yield return Case("MusicOverlapRules.HoldsLocation",
            () => MusicOverlapRules.HoldsLocation("swamp", "swamp", null, false));
        yield return Case("MusicOverlapRules.Allow", () =>
        {
            MusicOverlapRules.Allow(MusicOverlapMode.Both, false, true, 1f, 2f);
            MusicOverlapRules.Allow(MusicOverlapMode.KeepPlaying, false, true, 1f, 2f);
            return MusicOverlapRules.Allow(MusicOverlapMode.Closest, false, true, 1f, 2f);
        });
        yield return Case("ScaledVolume.BaseOf", () => ScaledVolume.BaseOf(false, 0.4f, 0.8f, 0.4f));
        yield return Case("CustomSoundRules.Normalise", () => CustomSoundRules.Normalise("SFX_Fire(Clone)"));
        yield return Case("CustomSoundRules.IsValid", () =>
        {
            CustomSoundRules.IsValid("x");
            CustomSoundRules.IsValid("a=b");
            return CustomSoundRules.IsValid("fire");
        });
        yield return Case("CustomSoundRules.ParseList", () =>
        {
            CustomSoundRules.ParseList("");
            return CustomSoundRules.ParseList("fire, hen");
        });
        yield return Case("CustomSoundRules.AddName", () =>
        {
            CustomSoundRules.AddName("fire", "fire");
            return CustomSoundRules.AddName("fire", "hen");
        });
        yield return Case("CustomSoundRules.RemoveName", () =>
        {
            CustomSoundRules.RemoveName("fire", "hen");
            return CustomSoundRules.RemoveName("fire, hen", "hen");
        });
        yield return Case("CustomSoundRules.BestMatch",
            () => CustomSoundRules.BestMatch(new[] { "wolf howl" }, "sfx_wolf_howl"));
        yield return Case("CustomSoundRules.Factor", () => CustomSoundRules.Factor(50f));
        yield return Case("FloatCompare.Same", () => FloatCompare.Same(1f, 1f));
        yield return Case("LoudnessRules.Rms", () =>
        {
            LoudnessRules.Rms(null, 0);
            return LoudnessRules.Rms(new[] { 0.5f, -0.5f }, 2);
        });
        yield return Case("LoudnessRules.Gain", () =>
        {
            LoudnessRules.Gain(float.NaN, 0.1f, 0.25f, 3f);
            LoudnessRules.Gain(0f, 0.1f, 0.25f, 3f);
            LoudnessRules.Gain(0.1f, 0.1f, 3f, 0.25f);
            return LoudnessRules.Gain(0.2f, 0.1f, 0.25f, 3f);
        });
        yield return Case("LoudnessEstimate.Add", () =>
        {
            var estimate = new LoudnessEstimate();
            estimate.Add(float.NaN);
            return estimate.Add(0.2f);
        });
        yield return Case("MasterVolumeRules.MuteFromVolume", () =>
        {
            MasterVolumeRules.MuteFromVolume(float.NaN);
            return MasterVolumeRules.MuteFromVolume(0.5f);
        });
        yield return Case("MasterVolumeRules.VolumeFromMute", () =>
        {
            MasterVolumeRules.VolumeFromMute(float.NaN);
            return MasterVolumeRules.VolumeFromMute(50f);
        });
        yield return Case("MasterVolumeRules.SameMute", () => MasterVolumeRules.SameMute(1f, 1f));
        yield return Case("SoundClassifier.Classify", () =>
        {
            SoundClassifier.Classify("sfx_wolf_haul", "Wolf_cub(Clone)");
            SoundClassifier.Classify("sfx_OpenPortal", "portal_wood(Clone)");
            SoundClassifier.Classify("fx_hen_love", "Hen(Clone)");
            SoundClassifier.Classify("sfx_shieldgenerator", "piece_shieldgenerator(Clone)");
            return SoundClassifier.Classify("sfx_thunder", "ThunderStorm");
        });
        yield return Case("SoundEnglish.Of", () =>
        {
            SoundEnglish.Of("");
            return SoundEnglish.Of("sfx_wolf_haul");
        });
        yield return Case("SoundIdentity.IsGeneric", () => SoundIdentity.IsGeneric("sfx"));
        yield return Case("SoundIdentity.Make", () =>
        {
            SoundIdentity.Make("sfx_fire", "Fire", "clip");
            return SoundIdentity.Make("SFX", "Hen(Clone)", "hen_cluck");
        });
        yield return Case("SoundMixRules.Factor", () =>
        {
            SoundMixRules.Factor(float.NaN, 0f);
            return SoundMixRules.Factor(50f, 50f);
        });
        yield return Case("SoundMixRules.Level", () =>
        {
            SoundMixRules.Level(float.NaN);
            SoundMixRules.Level(200f);
            return SoundMixRules.Level(50f);
        });
        yield return Case("SoundMixRules.IsMenuSlider", () => SoundMixRules.IsMenuSlider(SoundSlider.Master));
        yield return Case("SoundMixRules.GroupOn", () => SoundMixRules.GroupOn(SoundSlider.Weather, true, false));
    }

    private static TestCaseData Case(string rule, Func<object> call)
    {
        return new TestCaseData(rule, call).SetName("DebugOn_" + rule.Replace('.', '_') + "_LogsItsResult");
    }

    [TestCaseSource(nameof(Rules))]
    public void DebugOn_TheRuleLogsItsResult(string rule, Func<object> call)
    {
        object result = call();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(_lines.Any(line => line.StartsWith(rule, StringComparison.Ordinal)), Is.True,
                "no line starts with " + rule + ": " + string.Join(" | ", _lines));
        }
    }

    [Test]
    public void DebugOff_NothingIsWritten()
    {
        RuleLog.DebugOn = () => false;

        MusicFadeRules.Progress(1f, 2f);
        SoundMixRules.Factor(10f, 10f);

        Assert.That(_lines, Is.Empty);
    }
}
