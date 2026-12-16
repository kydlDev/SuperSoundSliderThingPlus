// SoundSweeper.cs - TEST ONLY: plays every sound effect prefab of the game once (a few frames each), reads ...

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using SuperSoundSliderThingPlus.Integrations.Harmony;
using SuperSoundSliderThingPlus.Integrations.Valheim;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     TEST ONLY: plays every sound effect prefab of the game once (a few frames each), reads what the mod and the
///     mixer do to it and logs one "SWEEP" line per sound. Answers: which sounds follow the master (their AudioSource
///     goes through a mixer group, so the game's master volume reaches them) and which category the mod puts each one
///     in. Reads and instantiates sound prefabs next to the player; changes no mod state.
/// </summary>
internal sealed class SoundSweeper : MonoBehaviour
{
    private const int FramesPerSound = 3;
    private const float LateSeconds = 0.5f;
    private const float SpawnDistance = 6f;
    private const float MinRaw = 0.0005f;
    private const float RatioTolerance = 0.02f;
    private const string NoGroup = "(none)";
    private static SoundSweeper _current;

    internal bool Done { get; private set; }
    internal string Summary { get; private set; } = "not started";

    /// <summary>Expected outcome: a sweep is running (true), or the player is missing (false).</summary>
    internal static bool Begin()
    {
        bool started = Player.m_localPlayer != null;
        if (started)
        {
            if (_current != null)
            {
                Destroy(_current.gameObject);
            }

            var host = new GameObject("SSST_SoundSweep");
            _current = host.AddComponent<SoundSweeper>();
            _current.StartCoroutine(_current.Run());
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.Begin: returns {started}");
        }

        return started;
    }

    internal static string State()
    {
        string stateResult = _current == null ? "not started" : _current.Summary;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundSweeper.State: returns {stateResult}");
        }

        return stateResult;
    }

    internal static bool IsDone()
    {
        bool isDoneResult = _current != null && _current.Done;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundSweeper.IsDone: returns {isDoneResult}");
        }

        return isDoneResult;
    }

    private IEnumerator Run()
    {
        List<GameObject> prefabs = FindPrefabs();
        var stats = new SweepStats();
        Vector3 position = Player.m_localPlayer.transform.position +
                           Player.m_localPlayer.transform.forward * SpawnDistance;
        ModLog.Info("SWEEP start: " + prefabs.Count + " sound prefabs, game master volume " +
                    GameVolume.Master().ToString("F2", CultureInfo.InvariantCulture));
        foreach (GameObject prefab in prefabs)
        {
            yield return StartCoroutine(SweepOne(prefab, position, stats));
        }

        Summary = stats.Describe();
        ModLog.Info("SWEEP done: " + Summary);
        Done = true;
    }

    /// <summary>Every sound prefab of the game (a ZSFX with an AudioSource, not in a scene), sorted by name.</summary>
    private static List<GameObject> FindPrefabs()
    {
        var prefabs = new List<GameObject>();
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!go.scene.IsValid() && go.GetComponent<ZSFX>() != null && go.GetComponent<AudioSource>() != null)
            {
                prefabs.Add(go);
            }
        }

        prefabs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.FindPrefabs: returns {prefabs.Count} prefab(s)");
        }

        return prefabs;
    }

    /// <summary>Plays one sound prefab for a few frames, waits for it to settle, records it and removes it.</summary>
    private IEnumerator SweepOne(GameObject prefab, Vector3 position, SweepStats stats)
    {
        GameObject instance = Instantiate(prefab, position, Quaternion.identity);
        ZSFX zsfx = instance.GetComponent<ZSFX>();
        AudioSource source = instance.GetComponent<AudioSource>();
        if (zsfx != null && !zsfx.m_playOnAwake)
        {
            zsfx.Play();
        }

        for (int i = 0; i < FramesPerSound; i++)
        {
            yield return null;
        }

        if (instance != null)
        {
            yield return StartCoroutine(WaitLate(instance, zsfx, source, stats));
        }

        if (instance != null)
        {
            Record(prefab, zsfx, source, stats);
            Destroy(instance);
            yield return null;
        }

        ModLog.Verbose($"SoundSweeper.SweepOne({prefab.name}): done, instance kept={instance != null}");
    }

    /// <summary>
    ///     Sounds with a start delay or a condition need longer: waits up to half a second until the source plays and
    ///     the patch has handled it.
    /// </summary>
    private IEnumerator WaitLate(GameObject instance, ZSFX zsfx, AudioSource source, SweepStats stats)
    {
        float waited = 0f;
        while (waited < LateSeconds && instance != null && !Settled(zsfx, source))
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (waited > 0f && instance != null)
        {
            stats.Late++;
        }

        ModLog.Verbose($"SoundSweeper.WaitLate: waited {waited}s");
    }

    /// <summary>Is the source playing and has the sound patch handled the sound?</summary>
    private static bool Settled(ZSFX zsfx, AudioSource source)
    {
        bool settled = source.isPlaying &&
                       ZsfxCustomUpdatePatch.TryGetLast(zsfx, out SoundCategory _, out float _, out float _);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.Settled: returns {settled}");
        }

        return settled;
    }

    /// <summary>Reads what the mod and the mixer did to the sound, counts it and logs one SWEEP line.</summary>
    private static void Record(GameObject prefab, ZSFX zsfx, AudioSource source, SweepStats stats)
    {
        bool known = ZsfxCustomUpdatePatch.TryGetLast(zsfx, out SoundCategory category, out float raw,
            out float scaled);
        string group = source.outputAudioMixerGroup != null ? source.outputAudioMixerGroup.name : NoGroup;
        bool playing = source.isPlaying;
        string categoryText = known ? category.ToString() : "unseen";
        float expected = known ? SoundLevels.Factor(category) : -1f;
        float ratio = known && raw > MinRaw ? scaled / raw : -1f;
        bool wrong = known && ratio >= 0f && Math.Abs(ratio - expected) > RatioTolerance;
        stats.Add(playing, group, categoryText, wrong);
        ModLog.Info("SWEEP " + Head(prefab, group, playing, categoryText) + Tail(raw, scaled, ratio, expected, wrong));
    }

    /// <summary>The first half of a SWEEP line: the prefab, its mixer group, whether it plays, its category.</summary>
    private static string Head(GameObject prefab, string group, bool playing, string categoryText)
    {
        string head = prefab.name + " (root " + prefab.transform.root.name + ") | group " + group + " | " +
                      (playing ? "playing" : "not playing") + " | category " + categoryText;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.Head: returns {head}");
        }

        return head;
    }

    /// <summary>The second half of a SWEEP line: the levels, the ratio and whether it is wrong.</summary>
    private static string Tail(float raw, float scaled, float ratio, float expected, bool wrong)
    {
        string tail = " | raw " + F3(raw) + " scaled " + F3(scaled) + " ratio " + F3(ratio) + " expected " +
                      F3(expected) + (wrong ? " | WRONG" : string.Empty) + " | played volume " +
                      F3(scaled * GameVolume.Sfx()) + " (scaled x mixer " +
                      GameVolume.Sfx().ToString("F2", CultureInfo.InvariantCulture) + ")";
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.Tail: returns {tail}");
        }

        return tail;
    }

    private static string F3(float value)
    {
        string text = value.ToString("F3", CultureInfo.InvariantCulture);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.F3(value={value}): returns {text}");
        }

        return text;
    }

    private static void Increment(SortedDictionary<string, int> map, string key)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.Increment(map={map}, key={key})");
        }

        int n;
        map.TryGetValue(key, out n);
        map[key] = n + 1;
    }

    private static string Join(SortedDictionary<string, int> map)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SoundSweeper.Join(map={map})");
        }

        var sb = new StringBuilder();
        foreach (KeyValuePair<string, int> pair in map)
        {
            if (sb.Length > 0)
            {
                sb.Append(", ");
            }

            sb.Append(pair.Key).Append(' ').Append(pair.Value);
        }

        return sb.ToString();
    }

    /// <summary>The counters of one sweep.</summary>
    private sealed class SweepStats
    {
        private readonly SortedDictionary<string, int> _categories = new();
        private readonly SortedDictionary<string, int> _groups = new();
        private int _noGroup;
        private int _notPlaying;
        private int _played;
        private int _ratioWrong;
        internal int Late { get; set; }

        internal void Add(bool playing, string group, string categoryText, bool wrong)
        {
            _played++;
            _notPlaying += playing ? 0 : 1;
            _noGroup += group == NoGroup ? 1 : 0;
            _ratioWrong += wrong ? 1 : 0;
            Increment(_groups, group);
            Increment(_categories, categoryText);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"SoundSweeper.SweepStats.Add: {_played} sound(s) so far");
            }
        }

        internal string Describe()
        {
            var sb = new StringBuilder();
            sb.Append(_played).Append(" sounds, ").Append(_notPlaying)
                .Append(" not playing even after waiting up to " + LateSeconds + " s (" + Late +
                        " needed the longer wait), ").Append(_noGroup)
                .Append(" without a mixer group (the master cannot reach them), ")
                .Append(_ratioWrong).Append(" with a wrong category factor; groups ").Append(Join(_groups))
                .Append("; categories ").Append(Join(_categories));
            string text = sb.ToString();
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"SoundSweeper.SweepStats.Describe: returns {text}");
            }

            return text;
        }
    }
}
