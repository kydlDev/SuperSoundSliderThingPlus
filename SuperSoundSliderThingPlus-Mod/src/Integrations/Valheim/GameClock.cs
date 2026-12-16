// GameClock.cs - Game-side clock for pure code: Unity's Time.time (seconds since the game started)

using KydlCore.Core;
using UnityEngine;

namespace SuperSoundSliderThingPlus.Integrations.Valheim;

/// <summary>Game-side clock for pure code: Unity's Time.time (seconds since the game started).</summary>
internal sealed class GameClock : IClock
{
    public float Now => Time.time;
}
