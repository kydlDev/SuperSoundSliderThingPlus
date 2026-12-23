using System.IO;
using BenchmarkDotNet.Attributes;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Benchmarks;

/// <summary>
///     Coverage suite for the music extras (1.0.4) on the path MusicMan runs every frame (skill microbenchmarking, use
///     case 1). Comparison axis: approach. The baseline is what the first version did every frame (work out the path of
///     the player's music file); the others are what a frame does now. The game asks to stop its location music every
///     frame, so HoldsLocation is measured with that request.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class MusicRulesBenchmarks
{
    private float _age;
    private string _always;
    private string _configFolder;
    private string _known;
    private string _location;
    private string _track;

    /// <summary>What the player wrote for the music file ("" = the setting is not used, the usual case).</summary>
    [Params("", "song.ogg")]
    public string Written { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _configFolder = Path.GetTempPath();
        _always = "location_haldor";
        _location = new string(_always.ToCharArray());
        _track = "CombatEventL1";
        _known = new string(Written.ToCharArray());
        _age = 1.7f;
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

    /// <summary>Every frame while a track plays all the time: the game's request to stop it.</summary>
    [Benchmark]
    public bool HoldsStop()
    {
        return MusicOverlapRules.HoldsLocation(_always, _location, null, false);
    }

    /// <summary>Every frame during a raid or a boss fight.</summary>
    [Benchmark]
    public bool MayPlayOver()
    {
        return MusicOverlapRules.MayPlayOverAlways(_track, false, true);
    }

    /// <summary>Every frame while a track fades out.</summary>
    [Benchmark]
    public float Fade()
    {
        return MusicFadeRules.LeavingFactor(MusicFadeRules.Progress(_age, 4f));
    }
}
