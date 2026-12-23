using BenchmarkDotNet.Attributes;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Benchmarks;

/// <summary>The name of a generic sound, made from its owner and clip; its cost has no size to vary.</summary>
// Runs: loaded object
[MemoryDiagnoser]
public class SoundIdentityBenchmarks
{
    private string _owner;

    [GlobalSetup]
    public void Setup()
    {
        _owner = "Hen(Clone)";
    }

    /// <summary>
    ///     Widening a generic name with owner and clip (once per sound, and when a generic sound plays another clip).
    /// </summary>
    [Benchmark]
    public string Identity()
    {
        return SoundIdentity.Make("SFX", _owner, "hen_cluck");
    }
}
