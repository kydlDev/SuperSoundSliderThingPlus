using BenchmarkDotNet.Attributes;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Benchmarks;

/// <summary>
///     The rules that read a sound's name, once per new sound, with the name lengths the game really has. Comparison
///     axis: scale (the sound name).
/// </summary>
// Runs: loaded object
[MemoryDiagnoser]
public class SoundNameBenchmarks
{
    private static readonly string[] CustomNames =
        { "sfx_wolf_haul", "sfx_fire", "hen", "randomambientbase/wind", "boar" };

    private string _owner;
    private string _sound;

    [Params("sfx_wolf_haul", "sfx_OpenPortal(Clone)", "fx_hen_love(Clone)")]
    public string Sound { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _sound = Sound;
        _owner = "Hen(Clone)";
    }

    /// <summary>Classifying a new sound (once per sound).</summary>
    [Benchmark]
    public int Classify()
    {
        return (int)SoundClassifier.Classify(_sound, _owner);
    }

    /// <summary>
    ///     Matching a sound against the player's own slider names (once per sound, again when a slider is added or
    ///     removed).
    /// </summary>
    [Benchmark]
    public int CustomMatch()
    {
        return CustomSoundRules.BestMatch(CustomNames, CustomSoundRules.Normalise(_sound));
    }

    /// <summary>The English name (once per sound listed, once per slider).</summary>
    [Benchmark]
    public string English()
    {
        return SoundEnglish.Of(CustomSoundRules.Normalise(_sound));
    }
}
