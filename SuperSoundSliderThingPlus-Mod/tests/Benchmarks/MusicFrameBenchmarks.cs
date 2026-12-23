using BenchmarkDotNet.Attributes;
using SuperSoundSliderThingPlus.Features.Music.Domain;

namespace SuperSoundSliderThingPlus.Benchmarks;

/// <summary>
///     What the music extras decide in a frame of their own (1.0.4), whatever the player wrote in the settings. The
///     game asks to stop its location music every frame, so HoldsLocation is measured with that request.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class MusicFrameBenchmarks
{
    private float _age;
    private string _always;
    private string _location;
    private string _track;

    [GlobalSetup]
    public void Setup()
    {
        _always = "location_haldor";
        _location = new string(_always.ToCharArray());
        _track = "CombatEventL1";
        _age = 1.7f;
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
