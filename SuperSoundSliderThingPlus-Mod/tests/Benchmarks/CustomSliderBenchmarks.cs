using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Benchmarks;

/// <summary>
///     The player's own sound sliders at the biggest size the mod allows (Claude\lessons\BENCHMARK_GUIDE.md; the limit
///     is CustomSoundRules.MaxNames = 40). Comparison axis: scale (names in the list) and before / after a change.
///     MatchLoadedSounds runs in ONE frame after a slider changed: every loaded sound looks for its slider again
///     (budget 1 ms per frame, because dragging a slider changes it every frame). ReadTheList runs once per change of
///     the settings (budget 1 ms for the same reason).
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class CustomSliderBenchmarks
{
    private const int LoadedSounds = 300; // a big base: fires, torches, animals, stations

    private static readonly string[] Known =
        { "sfx_wolf_haul", "sfx_fire_loop", "sfx/hen/hen_cluck", "randomambientbase/wind", "sfx_boar_idle" };

    private List<string> _names;
    private string[] _sounds;
    private string _text;

    [Params(5, 40)] public int Names { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        string[] names = new string[Names];
        for (int i = 0; i < names.Length; i++)
        {
            names[i] = i % 5 == 0 ? Known[i / 5 % Known.Length] : "my sound " + i; // most match nothing here
        }

        _text = string.Join(", ", names);
        _names = CustomSoundRules.ParseList(_text);
        _sounds = new string[LoadedSounds];
        for (int i = 0; i < _sounds.Length; i++)
        {
            _sounds[i] = Known[i % Known.Length] + "_" + i;
        }
    }

    /// <summary>Before 1.0.4: both spellings of every name were built and searched for every sound.</summary>
    [Benchmark(Baseline = true
        )
    ]
    public
        int
        MatchLoadedSoundsBefore
        (
        )
    {
        int
            found
                =
                0
            ;
        foreach
        (
            string
                sound
            in
            _sounds
        )
        {
            int
                best
                    =
                    -
                        1
                ;
            for
            (
                int
                i = 0;
                i < _names.Count;
                i++)
            {
                string name = _names[i];
                bool contained = sound.Contains(name) || sound.Contains(name.Replace(' ', '_'));


                if (contained && (best < 0 || name.Length > _names[best].Length))
                {
                    best = i;
                }
            }

            found += best;
        }

        return found;
    }

    /// <summary>All loaded sounds look for their slider in one frame.</summary>
    [Benchmark]
    public int MatchLoadedSounds()
    {
        int found = 0;
        foreach (string sound in _sounds)
        {
            found += CustomSoundRules.BestMatch(_names, sound);
        }

        return found;
    }

    /// <summary>The list in the settings is read again.</summary>
    [Benchmark]
    public int ReadTheList()
    {
        return CustomSoundRules.ParseList(_text).Count;
    }
}
