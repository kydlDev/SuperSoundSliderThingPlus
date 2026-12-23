using System.IO;
using BenchmarkDotNet.Attributes;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Benchmarks;

/// <summary>
///     Coverage suite for the music extras (1.0.4) on the path MusicMan runs every frame (skill microbenchmarking, use
///     case 1). Comparison axis: approach. The baseline is what the first version did every frame (work out the path of
///     the player's music file); the other is what a frame does now. The rules that do not read the setting are in
///     MusicFrameBenchmarks.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class MusicRulesBenchmarks
{
    private string _configFolder;
    private string _known;

    /// <summary>What the player wrote for the music file ("" = the setting is not used, the usual case).</summary>
    [Params("", "song.ogg")]
    public string Written { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _configFolder = Path.GetTempPath();
        _known = new string(Written.ToCharArray());
    }

    /// <summary>Before: the folder and the path were put together every frame.</summary>
    [Benchmark(Baseline = true)]
    public string PathEveryFrame()
    {
        return ExternalMusicRules.ResolvePath(Written,
            Path.Combine(_configFolder, "SuperSoundSliderThingPlus", "Music"));
    }

    /// <summary>Now: one comparison, the path is worked out when the setting changes.</summary>
    [Benchmark]
    public bool SettingChanged()
    {
        return Written != _known;
    }
}
