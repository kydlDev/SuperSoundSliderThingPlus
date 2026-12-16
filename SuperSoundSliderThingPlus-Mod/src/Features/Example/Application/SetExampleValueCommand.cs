// SetExampleValueCommand.cs - EXAMPLE command: the player (hub slider) or a test hook asks for a new example value. ...

using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Example.Application;

/// <summary>
///     EXAMPLE command: the player (hub slider) or a test hook asks for a new example value. Immutable data.
/// </summary>
internal sealed class SetExampleValueCommand : Command<float>
{
    internal SetExampleValueCommand(float requested)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SetExampleValueCommand.SetExampleValueCommand(requested={requested})");
        }

        Requested = requested;
    }

    internal float Requested { get; }
}
