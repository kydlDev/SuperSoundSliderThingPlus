// SkippedUpdateTestHooks.cs - TEST ONLY: a portal hum and a far looping sound, whose own volume update another mod ...

using System;
using System.Globalization;
using HarmonyLib;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SuperSoundSliderThingPlus.Testing.TestHooks;

/// <summary>
///     TEST ONLY: a portal hum and a far looping sound, whose own volume update another mod skips (FiresEasyBakeMeshes:
///     finished fades, and sounds more than 60 m away). The volume must stay what the slider says instead of getting
///     quieter in every frame.
/// </summary>
internal static class SkippedUpdateTestHooks
{
    private const float PortalMetres = 4f;
    private const float NearMetres = 3f;
    private const float MinVolume = 0.0005f;

    private static readonly AccessTools.FieldRef<EffectFade, float> BaseVolume =
        AccessTools.FieldRefAccess<EffectFade, float>("m_baseVolume");

    private static GameObject _portal;
    private static AudioSource _hum;
    private static float _humBase;
    private static GameObject _loop;
    private static AudioSource _loopSource;
    private static float _loopMarked;

    /// <summary>
    ///     A real portal in front of the player with its "target found" hum on. The portal's own check would switch the
    ///     hum off again (it has no partner), so that check is stopped.
    /// </summary>
    [TestHook("SuperSoundSliderThingPlus.portalHum.place")]
    private static string PlacePortal()
    {
        Clear();
        Player player = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("portal_wood") : null;
        string answer = "Failed: player " + (player != null) + ", portal prefab " + (prefab != null);
        if (player != null && prefab != null)
        {
            _portal = Object.Instantiate(prefab, player.transform.position + player.transform.forward * PortalMetres,
                Quaternion.identity);
            answer = StartHum(_portal.GetComponentInChildren<TeleportWorld>());
        }

        ModLog.Info("SkippedUpdateTestHooks: PORTAL " + answer);
        return answer;
    }

    /// <summary>Is the hum's volume now `expected` x the volume the game gives a finished fade?</summary>
    [TestHook("SuperSoundSliderThingPlus.portalHum.near")]
    private static bool HumNear(double expected, double tolerance)
    {
        return Near("portal hum", _hum, _humBase, expected, tolerance);
    }

    /// <summary>A looping sound 3 m in front of the player.</summary>
    [TestHook("SuperSoundSliderThingPlus.loop.place")]
    private static string PlaceLoop(string prefab)
    {
        Clear();
        Player player = Player.m_localPlayer;
        GameObject source = SoundTestHooks.FindPrefab(prefab);
        string answer = "Failed: player " + (player != null) + ", prefab " + (source != null);
        if (player != null && source != null)
        {
            _loop = Object.Instantiate(source, player.transform.position + player.transform.forward * NearMetres,
                Quaternion.identity);
            _loopSource = _loop.GetComponentInChildren<AudioSource>();
            SoundTestHooks.StartIfIdle(_loop);
            answer = _loopSource != null && _loopSource.loop ? "looping " + _loop.name : "Failed: not a looping sound";
        }

        ModLog.Info("SkippedUpdateTestHooks: LOOP " + answer);
        return answer;
    }

    /// <summary>Remembers the loop's volume and moves it `metres` away from the player.</summary>
    [TestHook("SuperSoundSliderThingPlus.loop.moveAway")]
    private static string MoveLoopAway(double metres)
    {
        string answer = "Failed: no loop or no player";
        if (_loop != null && _loopSource != null && Player.m_localPlayer != null)
        {
            Transform player = Player.m_localPlayer.transform;
            _loopMarked = _loopSource.volume;
            _loop.transform.position = player.position + player.forward * (float)metres;
            answer = "moved, volume " + _loopMarked.ToString("F4", CultureInfo.InvariantCulture);
        }

        ModLog.Info("SkippedUpdateTestHooks: LOOP " + answer);
        return answer;
    }

    /// <summary>Is the loop's volume now `expected` x the volume it had just before it was moved?</summary>
    [TestHook("SuperSoundSliderThingPlus.loop.near")]
    private static bool LoopNear(double expected, double tolerance)
    {
        return Near("far loop", _loopSource, _loopMarked, expected, tolerance);
    }

    /// <summary>Removes the portal and the loop.</summary>
    [TestHook("SuperSoundSliderThingPlus.skipped.clear")]
    private static bool Clear()
    {
        if (_portal != null && ZNetScene.instance != null)
        {
            ZNetScene.instance.Destroy(_portal);
        }

        if (_loop != null)
        {
            Object.Destroy(_loop);
        }

        _portal = _loop = null;
        _hum = _loopSource = null;
        _humBase = _loopMarked = 0f;
        bool cleared = _portal == null && _loop == null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SkippedUpdateTestHooks.Clear: returns {cleared}");
        }

        return cleared;
    }

    private static string StartHum(TeleportWorld portal)
    {
        EffectFade fade = portal != null ? portal.m_target_found : null;
        _hum = fade != null ? fade.GetComponentInChildren<AudioSource>() : null;
        string answer = "Failed: portal " + (portal != null) + ", fade " + (fade != null) + ", hum " + (_hum != null);
        if (_hum != null)
        {
            portal.CancelInvoke();
            _humBase = BaseVolume(fade);
            fade.SetActive(true);
            answer = "portal hum on, volume " + _humBase.ToString("F3", CultureInfo.InvariantCulture);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SkippedUpdateTestHooks.StartHum: returns {answer}");
        }

        return answer;
    }

    private static bool Near(string what, AudioSource source, float full, double expected, double tolerance)
    {
        float volume = source != null ? source.volume : float.NaN;
        double ratio = full > MinVolume ? volume / full : double.NaN;
        bool near = Math.Abs(ratio - expected) <= tolerance;
        ModLog.Info("SkippedUpdateTestHooks: " + what + " volume " +
                    volume.ToString("F4", CultureInfo.InvariantCulture) + " of " +
                    full.ToString("F4", CultureInfo.InvariantCulture) + " = " +
                    ratio.ToString("F3", CultureInfo.InvariantCulture) + ", expected " +
                    expected.ToString("F3", CultureInfo.InvariantCulture) + " -> " + (near ? "ok" : "WRONG"));
        return near;
    }
}
