// MobTestHooks.cs - TEST ONLY: spawns real creatures around the player so the sounds the all-sounds sweep ...

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     TEST ONLY: spawns real creatures around the player so the sounds the all-sounds sweep could not make (creature
///     footsteps, attacks, hits) are played by the game itself and handled by the sound patch, then reports which
///     (sound | owner) pairs the patch saw and in which category.
/// </summary>
internal static class MobTestHooks
{
    private const float AboveGround = 0.3f;
    private const float LowestDryGround = 31f;
    private const int SearchSteps = 2;
    private const int Directions = 16;


    private static readonly List<GameObject> Spawned = new();

    /// <summary>
    ///     Puts the player `metres` from the lab start (the spawn house), on the same side as the arena spot, on flat
    ///     dry ground (tries 16 directions, flattest wins). Zones need a few seconds to load afterwards.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mob.moveAway")]
    private static string MoveAway(double metres)
    {
        Player player = Player.m_localPlayer;
        string result = player == null || ZoneSystem.instance == null
            ? "Failed: no player or zones"
            : MoveToBest(player, metres);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTestHooks.MoveAway(metres={metres}): returns {result}");
        }

        return result;
    }

    /// <summary>
    ///     Tries 16 directions around the lab start; the flattest dry spot wins and the player goes there.
    /// </summary>
    private static string MoveToBest(Player player, double metres)
    {
        Vector3 start = AppDomain.CurrentDomain.GetData("Kydl.TestArena.Start") is Vector3 s
            ? s
            : player.transform.position;
        Vector3 flat = player.transform.position - start;
        flat.y = 0f;
        float baseAngle = flat.sqrMagnitude > 1f ? Mathf.Atan2(flat.z, flat.x) : 0f;
        Vector3 best = Vector3.zero;
        float bestSpread = float.MaxValue;
        for (int i = 0; i < Directions; i++)
        {
            float angle = baseAngle + i * Mathf.PI * 2f / Directions;
            Vector3 at = start + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (float)metres;
            float spread = HeightSpread(at);
            if (spread < bestSpread)
            {
                bestSpread = spread;
                best = at;
            }
        }

        string result = bestSpread >= float.MaxValue
            ? "Failed: no dry ground " + metres + " m from the start"
            : Teleport(player, best, start, bestSpread);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTestHooks.MoveToBest(metres={metres}): returns {result}");
        }

        return result;
    }

    /// <summary>The ground height spread around a spot (a 5 x 5 grid, 10 m apart); float.MaxValue for water.</summary>
    private static float HeightSpread(Vector3 at)
    {
        float lo = float.MaxValue;
        float hi = float.MinValue;
        for (int dx = -SearchSteps; dx <= SearchSteps; dx++)
        {
            for (int dz = -SearchSteps; dz <= SearchSteps; dz++)
            {
                float h = ZoneSystem.instance.GetGroundHeight(at + new Vector3(dx * 10f, 0f, dz * 10f));
                lo = Mathf.Min(lo, h);
                hi = Mathf.Max(hi, h);
            }
        }

        float spread = lo < LowestDryGround ? float.MaxValue : hi - lo; // water (sea level is 30) never wins
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTestHooks.HeightSpread(at={at}): returns {spread}");
        }

        return spread;
    }

    /// <summary>Puts the player on the spot (body, transform, world reference point) and says where.</summary>
    private static string Teleport(Player player, Vector3 spot, Vector3 start, float spread)
    {
        Vector3 best = spot;
        best.y = ZoneSystem.instance.GetGroundHeight(best) + AboveGround;
        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.position = best;
        }

        player.transform.position = best;
        player.transform.rotation = Quaternion.identity;
        if (ZNet.instance != null)
        {
            ZNet.instance.SetReferencePosition(best);
        }

        float away = Vector3.Distance(new Vector3(best.x, 0f, best.z), new Vector3(start.x, 0f, start.z));
        string text = "moved to " + best.ToString("F0", CultureInfo.InvariantCulture) + ", " +
                      away.ToString("F0", CultureInfo.InvariantCulture) + " m from the lab start, height spread " +
                      spread.ToString("F1", CultureInfo.InvariantCulture) + " m";
        ModLog.Info("MobTestHooks: " + text);
        return text;
    }

    /// <summary>
    ///     Makes sure the player is NOT flying (creatures cannot reach a flying player, so they never attack). Reports
    ///     the state before and after; god mode is left alone.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mob.noFly")]
    private static string NoFly()
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "Failed: no player";
        }

        FieldInfo field = AccessTools.Field(typeof(Player), "m_debugFly");
        if (field == null)
        {
            return "Failed: Player has no m_debugFly field";
        }

        bool before = (bool)field.GetValue(player);
        if (before)
        {
            MethodInfo toggle = AccessTools.Method(typeof(Player), "ToggleDebugFly");
            if (toggle == null)
            {
                return "Failed: Player has no ToggleDebugFly";
            }

            toggle.Invoke(player, null);
        }

        bool after = (bool)field.GetValue(player);
        string text = "fly before " + before + " after " + after + ", god mode " + player.InGodMode() + ", ghost " +
                      player.InGhostMode() + ", flying " + player.IsFlying();
        ModLog.Info("MobTestHooks: " + text);
        return text;
    }

    /// <summary>
    ///     Starts the creature tour: every creature prefab, one at a time, `seconds` each (optional name filter).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mob.tourStart")]
    private static bool TourStart(double seconds, string filter)
    {
        bool tourStartResult = MobTour.Begin((float)seconds, filter);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTestHooks.TourStart: returns {tourStartResult}");
        }

        return tourStartResult;
    }

    /// <summary>Has the creature tour finished?</summary>
    [TestHook("SuperSoundSliderThingPlus.mob.tourDone")]
    private static bool TourDone()
    {
        bool tourDoneResult = MobTour.IsDone();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTestHooks.TourDone: returns {tourDoneResult}");
        }

        return tourDoneResult;
    }

    /// <summary>The tour's result line.</summary>
    [TestHook("SuperSoundSliderThingPlus.mob.tourSummary")]
    private static string TourSummary()
    {
        string tourSummaryResult = MobTour.State();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTestHooks.TourSummary: returns {tourSummaryResult}");
        }

        return tourSummaryResult;
    }

    /// <summary>Turns the player's ghost mode (monsters ignore a ghost) on or off.</summary>
    [TestHook("SuperSoundSliderThingPlus.mob.ghost")]
    private static string Ghost(bool on)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MobTestHooks.Ghost(on={on})");
        }

        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "Failed: no player";
        }

        player.SetGhostMode(on);
        return "ghost " + on;
    }

    /// <summary>
    ///     Spawns one of each listed creature prefab (comma separated) in a ring 6 to 12 m around the player. Returns
    ///     what was spawned and what was not found.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mob.spawn")]
    private static string Spawn(string prefabs)
    {
        Player player = Player.m_localPlayer;
        if (player == null || ZNetScene.instance == null)
        {
            return "Failed: no player or scene";
        }

        var done = new StringBuilder();
        var missing = new StringBuilder();
        string[] names = prefabs.Split(',');
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i].Trim();
            GameObject prefab = ZNetScene.instance.GetPrefab(name);
            if (prefab == null)
            {
                missing.Append(name).Append(' ');
                continue;
            }

            float angle = (i + 0.5f) / names.Length * Mathf.PI * 2f;
            Vector3 position = player.transform.position +
                               new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (6f + i % 3 * 3f);
            Spawned.Add(Object.Instantiate(prefab, position, Quaternion.identity));
            done.Append(name).Append(' ');
        }

        string text = "spawned: " + done + "| missing: " + missing;
        ModLog.Info("MobTestHooks: " + text);
        return text;
    }

    /// <summary>
    ///     Logs every (sound | owner) pair the patch has seen in a category other than the default list and returns how
    ///     many distinct pairs it has seen so far.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mob.report")]
    private static int Report()
    {
        ModLog.Info("MobTestHooks: REPORT distinct pairs " + SoundRecorder.Distinct + " | " + SoundRecorder.Summary());
        ModLog.Info("MobTestHooks: PAIRS " + SoundRecorder.List());
        return SoundRecorder.Distinct;
    }

    /// <summary>
    ///     Forgets the sounds seen so far (call before spawning so the report shows only what the creatures made).
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.mob.forget")]
    private static bool Forget()
    {
        bool forgetResult = SoundRecorder.Clear();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobTestHooks.Forget: returns {forgetResult}");
        }

        return forgetResult;
    }

    /// <summary>Removes every spawned creature.</summary>
    [TestHook("SuperSoundSliderThingPlus.mob.clear")]
    private static bool Clear()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose("MobTestHooks.Clear: called");
        }

        foreach (GameObject go in Spawned)
        {
            if (go != null && ZNetScene.instance != null)
            {
                ZNetScene.instance.Destroy(go);
            }
        }

        Spawned.Clear();
        return Spawned.Count == 0;
    }
}
