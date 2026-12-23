// MobTour.cs - TEST ONLY: spawns every creature prefab of the game one at a time in front of the (god ...

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     TEST ONLY: spawns every creature prefab of the game one at a time in front of the (god mode) player, lets it act
///     for a number of seconds so it can engage and attack, removes it, and logs which (sound | owner) pairs the sound
///     patch saw because of it. Needs the lab's CreaturesHostile on.
/// </summary>
internal sealed class MobTour : MonoBehaviour
{
    private const float AboveGround = 0.3f;

    private const float ClearRadius = 150f;
    private const float SpawnDistance = 5f;
    private const float NearBack = 20f;
    private const float FarBack = 45f;
    private const float OneThird = 1f / 3f;
    private const float TwoThirds = 2f / 3f;
    private const int PhaseNear = 0;
    private const int PhaseMid = 1;
    private const int PhaseFar = 2;
    private const float NatureRadius = 180f;
    private static MobTour _current;
    private string _filter;
    private float _seconds;
    internal string Summary { get; private set; } = "not started";
    internal bool Done { get; private set; }

    /// <summary>Expected outcome: true when the tour started, false without a player or scene.</summary>
    internal static bool Begin(float seconds, string filter)
    {
        bool started = Player.m_localPlayer != null && ZNetScene.instance != null;
        if (started)
        {
            Launch(seconds, filter);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.Begin(seconds={seconds}, filter={filter}): returns {started}");
        }

        return started;
    }

    /// <summary>Replaces a running tour by a new one and starts it.</summary>
    private static void Launch(float seconds, string filter)
    {
        if (_current != null)
        {
            Destroy(_current.gameObject);
        }

        var host = new GameObject("SSST_MobTour");
        _current = host.AddComponent<MobTour>();
        _current._seconds = seconds;
        _current._filter = filter ?? "";
        _current.StartCoroutine(_current.Run());
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.Launch(seconds={seconds}, filter={filter}): started");
        }
    }

    internal static string State()
    {
        string stateResult = _current == null ? "not started" : _current.Summary;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTour.State: returns {stateResult}");
        }

        return stateResult;
    }

    internal static bool IsDone()
    {
        bool isDoneResult = _current != null && _current.Done;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTour.IsDone: returns {isDoneResult}");
        }

        return isDoneResult;
    }

    private static HashSet<string> Pairs()
    {
        var pairs = new HashSet<string>(SoundRecorder.List()
            .Split(new[] { "; " }, StringSplitOptions.RemoveEmptyEntries));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.Pairs: returns {pairs.Count} pair(s)");
        }

        return pairs;
    }

    /// <summary>Are a local player and the scene there (so the tour can look around and remove things)?</summary>
    private static bool CanClear()
    {
        bool can = Player.m_localPlayer != null && ZNetScene.instance != null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.CanClear: returns {can}");
        }

        return can;
    }

    /// <summary>Destroys every listed object through the scene. Returns how many were listed.</summary>
    private static int DestroyAll(List<GameObject> victims)
    {
        foreach (GameObject go in victims)
        {
            if (go != null)
            {
                ZNetScene.instance.Destroy(go);
            }
        }

        int count = victims.Count;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.DestroyAll: returns {count}");
        }

        return count;
    }

    /// <summary>
    ///     Removes every creature (not the player) within 150 m of the player, so nothing else makes sounds or fights
    ///     the tour creature. Returns how many were removed.
    /// </summary>
    private static int ClearArea()
    {
        int removed = 0;
        if (CanClear())
        {
            Vector3 at = Player.m_localPlayer.transform.position;
            var victims = new List<GameObject>();
            foreach (Character c in Character.GetAllCharacters())
            {
                bool other = c != null && !(c is Player);
                if (other && Vector3.Distance(c.transform.position, at) <= ClearRadius)
                {
                    victims.Add(c.gameObject);
                }
            }

            removed = DestroyAll(victims);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.ClearArea: returns {removed}");
        }

        return removed;
    }

    /// <summary>Is the object a tree, log, rock or pickable (something that blocks the line of sight)?</summary>
    private static bool IsNature(GameObject go)
    {
        bool tree = go.GetComponent<TreeBase>() != null || go.GetComponent<TreeLog>() != null;
        bool rock = go.GetComponent<MineRock>() != null || go.GetComponent<MineRock5>() != null;
        bool nature = tree || rock || go.GetComponent<Pickable>() != null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.IsNature({go.name}): returns {nature}");
        }

        return nature;
    }

    /// <summary>
    ///     Removes every tree, stump, log, bush, boulder and pickable within 180 m of the player so creatures have a
    ///     clear line of sight. Returns how many were removed.
    /// </summary>
    private static int ClearNature()
    {
        int removed = 0;
        if (CanClear())
        {
            Vector3 at = Player.m_localPlayer.transform.position;
            var victims = new List<GameObject>();
            foreach (ZNetView view in FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
            {
                bool near = view != null && Vector3.Distance(view.transform.position, at) <= NatureRadius;
                if (near && IsNature(view.gameObject))
                {
                    victims.Add(view.gameObject);
                }
            }

            removed = DestroyAll(victims);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.ClearNature: returns {removed}");
        }

        return removed;
    }

    /// <summary>
    ///     Is this prefab a creature (not the player) that the filter and the restart / end points allow?
    /// </summary>
    private bool Wanted(GameObject prefab, string from, string until)
    {
        bool creature = prefab != null && prefab.GetComponent<Character>() != null &&
                        prefab.GetComponent<Player>() == null;
        bool wanted = creature && AllowedName(prefab.name, from, until);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTour.Wanted(prefab={prefab}): returns {wanted}");
        }

        return wanted;
    }

    /// <summary>Does the name pass the filter, the restart point (inclusive) and the end point (exclusive)?</summary>
    private bool AllowedName(string name, string from, string until)
    {
        bool filtered = _filter.Length == 0 || name.Contains(_filter);
        bool afterFrom = from.Length == 0 || string.CompareOrdinal(name, from) >= 0;
        bool beforeUntil = until.Length == 0 || string.CompareOrdinal(name, until) < 0;
        bool allowed = filtered && afterFrom && beforeUntil;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTour.AllowedName({name}): returns {allowed}");
        }

        return allowed;
    }

    /// <summary>The sorted names of the creatures the tour visits.</summary>
    private List<string> CollectNames()
    {
        // optional restart point: the environment variable SSST_TOUR_FROM (set by scripts\Run-MobTour.ps1 -From) skips
        // every creature before that name; SSST_TOUR_TO is the exclusive end point (scripts\Run-MobTour.ps1 -To)
        string from = Environment.GetEnvironmentVariable("SSST_TOUR_FROM") ?? "";
        string until = Environment.GetEnvironmentVariable("SSST_TOUR_TO") ?? "";
        var names = new List<string>();
        foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
        {
            if (Wanted(prefab, from, until))
            {
                names.Add(prefab.name);
            }
        }

        names.Sort();
        ModLog.Info("MobTour: " + names.Count + " creatures: " + string.Join(" ", names.ToArray()));
        return names;
    }

    /// <summary>Puts the player (body, transform and the world's reference point) at the position.</summary>
    private static void MovePlayer(Vector3 to)
    {
        Player p = Player.m_localPlayer;
        if (p != null)
        {
            Rigidbody body = p.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.position = to;
            }

            p.transform.position = to;
            if (ZNet.instance != null)
            {
                ZNet.instance.SetReferencePosition(to);
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.MovePlayer(to={to}): player there={p != null}");
        }
    }

    /// <summary>
    ///     0 for the first third of the time, 1 for the second, 2 for the last (how far the player stands).
    /// </summary>
    private static int PhaseAt(float waited, float seconds)
    {
        int phase = PhaseFar;
        if (waited < seconds * OneThird)
        {
            phase = PhaseNear;
        }
        else if (waited < seconds * TwoThirds)
        {
            phase = PhaseMid;
        }
        else
        {
            // the last third: the player stands the farthest away
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.PhaseAt(waited={waited}, seconds={seconds}): returns {phase}");
        }

        return phase;
    }

    /// <summary>Steps the player back from the creature: 20 m in phase 1, 45 m in phase 2.</summary>
    private static void StepBack(GameObject mob, Vector3 back, int phase)
    {
        Vector3 to = mob.transform.position + back * (phase == PhaseMid ? NearBack : FarBack);
        to.y = ZoneSystem.instance.GetGroundHeight(to) + AboveGround;
        MovePlayer(to);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.StepBack(phase={phase}): player moved to {to}");
        }
    }

    /// <summary>
    ///     Lets the creature act for the tour's seconds. It starts 5 m away (it must notice the player); then, without
    ///     respawning it, the player steps back so that it is 20 m and then 45 m away (ranged attacks, meteors, arrows,
    ///     spells), 1/3 of the time each.
    /// </summary>
    private IEnumerator Watch(GameObject mob, Vector3 back)
    {
        float waited = 0f;
        int phase = PhaseNear;
        while (waited < _seconds && mob != null)
        {
            waited += Time.deltaTime;
            int want = PhaseAt(waited, _seconds);
            if (want != phase && Player.m_localPlayer != null)
            {
                phase = want;
                StepBack(mob, back, phase);
            }

            yield return null;
        }

        ModLog.Verbose($"MobTour.Watch: waited {waited}s, last phase {phase}, creature alive={mob != null}");
    }

    /// <summary>One creature of the tour: spawn, watch, bring the player back, remove it, log the new pairs.</summary>
    private IEnumerator Visit(string name, Vector3 start, TourStats stats)
    {
        Player player = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance.GetPrefab(name);
        int extra = ClearArea();
        if (extra > 0)
        {
            ModLog.Info("MobTour: removed " + extra + " other creatures before " + name);
        }

        yield return null;
        HashSet<string> before = Pairs();
        Vector3 position = player.transform.position + player.transform.forward * SpawnDistance;
        GameObject mob = Instantiate(prefab, position, Quaternion.identity);
        yield return StartCoroutine(Watch(mob, -player.transform.forward));
        bool died = mob == null;
        MovePlayer(start);
        if (mob != null && ZNetScene.instance != null)
        {
            ZNetScene.instance.Destroy(mob);
        }

        HashSet<string> after = Pairs();
        after.ExceptWith(before);
        stats.Record(name, after.Count);
        ModLog.Info("MobTour: " + name + (died ? " (died early)" : "") + " -> " + after.Count +
                    " new sound pairs: " + string.Join("; ", new List<string>(after).ToArray()));
        yield return null;
    }

    /// <summary>Is there still a player and a prefab of that name (otherwise the tour stops)?</summary>
    private static bool CanVisit(string name)
    {
        bool can = Player.m_localPlayer != null && ZNetScene.instance != null &&
                   ZNetScene.instance.GetPrefab(name) != null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTour.CanVisit({name}): returns {can}");
        }

        return can;
    }

    private IEnumerator Run()
    {
        int nature = ClearNature();
        ModLog.Info("MobTour: removed " + nature + " trees, logs, rocks and pickables within " + NatureRadius +
                    " m of the player");
        yield return null;
        int cleared = ClearArea();
        ModLog.Info("MobTour: cleared " + cleared + " creatures within " + ClearRadius + " m of the player");
        yield return null;
        List<string> names = CollectNames();
        var stats = new TourStats();
        Vector3 start = Player.m_localPlayer != null ? Player.m_localPlayer.transform.position : Vector3.zero;
        foreach (string name in names)
        {
            if (!CanVisit(name))
            {
                break;
            }

            yield return StartCoroutine(Visit(name, start, stats));
        }

        Summary = "tour of " + names.Count + " creatures: " + stats.WithNew + " added sounds (" + stats.TotalNew +
                  " new pairs), " + SoundRecorder.Distinct + " pairs in total (" + SoundRecorder.Summary() +
                  "); added nothing new: " + stats.Quiet;
        ModLog.Info("MobTour: DONE " + Summary);
        Done = true;
    }

    /// <summary>What the tour found so far: creatures with new sounds, the new pairs, the quiet creatures.</summary>
    private sealed class TourStats
    {
        private readonly StringBuilder _quiet = new();
        internal int WithNew { get; private set; }
        internal int TotalNew { get; private set; }
        internal string Quiet => _quiet.ToString();

        internal void Record(string name, int newPairs)
        {
            if (newPairs > 0)
            {
                WithNew++;
                TotalNew += newPairs;
            }
            else
            {
                _quiet.Append(name).Append(' ');
            }

            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"MobTour.TourStats.Record({name}, newPairs={newPairs}): {WithNew} with new sounds");
            }
        }
    }
}
