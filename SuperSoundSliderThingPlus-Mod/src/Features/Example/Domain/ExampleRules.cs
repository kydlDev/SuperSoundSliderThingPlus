// ExampleRules.cs - EXAMPLE domain rule (template; replace with the mod's real rules). Pure: facts in, ...

using System;
using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Example.Domain;

/// <summary>
///     EXAMPLE domain rule (template; replace with the mod's real rules). Pure: facts in, decision out - no Unity /
///     Valheim / KydlCore types, no ModLog (the guard test ArchitectureRulesTests checks it), so every branch is
///     unit-tested (tests/Unit/ExampleRulesTests.cs).
/// </summary>
internal static class ExampleRules
{
    internal const float Min = 0f;
    internal const float Max = 10f;
    internal const float Default = 5f;
    internal const string NotANumber = "not a number";
    internal const string Clamped = "clamped into range";
    internal const string InRange = "in range";

    /// Expected outcome: Success with the value inside [Min, Max] (reason says whether it was clamped); Rejected for
    /// NaN / infinity.
    internal static OperationResponse<float> Decide(float requested)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ExampleRules.Decide(requested={requested})");
        }

        if (float.IsNaN(requested) || float.IsInfinity(requested))
        {
            var decide = OperationResponse<float>.Rejected(NotANumber);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"ExampleRules.Decide: returns {decide} (line 19)");
            }

            return decide;
        }

        float value = Math.Min(Math.Max(requested, Min), Max);
        {
            var decideResult =
                OperationResponse<float>.Success(value, Math.Abs(value - requested) < 1e-6f ? InRange : Clamped);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"ExampleRules.Decide: returns {decideResult} (line 21)");
            }

            return decideResult;
        }
    }
}
