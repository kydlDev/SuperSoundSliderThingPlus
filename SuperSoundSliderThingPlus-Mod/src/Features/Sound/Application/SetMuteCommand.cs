// SetMuteCommand.cs - The player (hub slider) or a test hook asks for a new mute level of one slider. ...

using KydlCore.Core;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Features.Sound.Application;

/// <summary>The player (hub slider) or a test hook asks for a new mute level of one slider. Immutable data.</summary>
internal sealed class SetMuteCommand : Command<float>
{
    internal SetMuteCommand(SoundSlider slider, float requested)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SetMuteCommand.SetMuteCommand(slider={slider}, requested={requested})");
        }

        Slider = slider;
        Requested = requested;
    }

    internal SoundSlider Slider { get; }
    internal float Requested { get; }
}
