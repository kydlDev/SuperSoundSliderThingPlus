// MuteExecutor.cs - Checks ownership FIRST, then runs the side effect through a delegate bound once in the ...

using System;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Features.Sound.Execution;

/// <summary>
///     Checks ownership FIRST, then runs the side effect through a delegate bound once in the constructor. Game-free;
///     the delegate is a method of the Infrastructure adapter (it writes the config entry).
/// </summary>
internal sealed class MuteExecutor
{
    private const double LogSeconds = 2d;

    internal const string NotOwner = "not the owner";
    internal const string Applied = "applied";
    private readonly Action<SoundSlider, float> _apply;
    private readonly IOwnership _owner;

    internal MuteExecutor(IOwnership owner, Action<SoundSlider, float> apply)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MuteExecutor.MuteExecutor(owner={owner}, apply={apply})");
        }

        if (owner == null)
        {
            throw new ArgumentNullException(nameof(owner));
        }

        if (apply == null)
        {
            throw new ArgumentNullException(nameof(apply));
        }

        _owner = owner;
        _apply = apply;
    }

    /// <summary>
    ///     Expected outcome: Success with the applied level; Rejected (nothing applied) when this client is not the
    ///     owner.
    /// </summary>
    internal OperationResponse<float> Apply(SoundSlider slider, float level)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MuteExecutor.Apply", LogSeconds, $"MuteExecutor.Apply(slider={slider}, level={level})");
        }

        if (!_owner.IsOwner)
        {
            var rejected = OperationResponse<float>.Rejected(NotOwner);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MuteExecutor.Apply:31", LogSeconds, $"MuteExecutor.Apply: returns {rejected} (line 31)");
            }

            return rejected;
        }

        _apply(slider, level);
        {
            var applyResult = OperationResponse<float>.Success(level, Applied);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MuteExecutor.Apply:33", LogSeconds, $"MuteExecutor.Apply: returns {applyResult} (line " +
                    $"33)");
            }

            return applyResult;
        }
    }
}
