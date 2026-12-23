using BenchmarkDotNet.Attributes;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Benchmarks;

/// <summary>
///     Coverage suite for the sound rules on the hot path (skill microbenchmarking, use case 1). ZSFX.CustomUpdate runs
///     for every playing sound every frame, so <see cref="SoundMixRules.Factor" /> and
///     <see cref="LoudnessRules.Gain" /> are measured per call. Inputs come from fields set up from [Params]. The rules that
///     read a sound's name are in SoundNameBenchmarks.
/// </summary>
// Runs: loaded object
[MemoryDiagnoser]
public class SoundRulesBenchmarks
{
    private float _category;

    private float _master;
    private float _measured;

    [Params(0f, 50f, 100f)] public float MasterMute { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _master = MasterMute;
        _category = 100f - MasterMute;
        _measured = 0.05f + MasterMute / 500f;
    }

    /// <summary>The per-sound, per-frame factor.</summary>
    [Benchmark(Baseline = true)]
    public float Factor()
    {
        return SoundMixRules.Factor(_master, _category).Value;
    }

    /// <summary>The loudness gain of one clip (once per clip, then cached by the mod).</summary>
    [Benchmark]
    public float Gain()
    {
        return LoudnessRules.Gain(_measured, 0.1f, 0.25f, 3f).Value;
    }

    /// <summary>The game volume to mute level conversion (a few times per second).</summary>
    [Benchmark]
    public float MuteFromVolume()
    {
        return MasterVolumeRules.MuteFromVolume(_measured).Value;
    }
}
