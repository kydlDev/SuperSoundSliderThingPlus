// ScaledVolumeTests.cs - The volume the mod scales when another mod skips the game's own volume update ...

using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Tests.Unit;

/// <summary>
///     The volume the mod scales when another mod skips the game's own volume update (FiresEasyBakeMeshes does that for
///     finished portal fades and for far sounds).
/// </summary>
[TestFixture]
public class ScaledVolumeTests
{
    /// The game's update ran: whatever the source holds is the game's own volume, also when it equals the last one the
    /// mod wrote.
    [TestCase(0.8f, 0.8f, 0.4f)]
    [TestCase(0.4f, 0.8f, 0.4f)]
    public void TheGamesOwnVolume_IsScaled(float now, float lastBase, float lastWritten)
    {
        Assert.That(ScaledVolume.BaseOf(true, now, lastBase, lastWritten), Is.EqualTo(now));
    }

    [Test]
    public void ASkippedUpdate_KeepsTheLastUnscaledVolume()
    {
        Assert.That(ScaledVolume.BaseOf(false, 0.4f, 0.8f, 0.4f), Is.EqualTo(0.8f));
    }

    [Test]
    public void ASkippedUpdateWithAVolumeOfSomebodyElse_TakesThatVolume()
    {
        Assert.That(ScaledVolume.BaseOf(false, 0.6f, 0.8f, 0.4f), Is.EqualTo(0.6f));
    }

    /// The player hears the same volume after 1000 skipped frames, and a slider moved in the meantime still counts.
    [Test]
    public void ManySkippedUpdates_NeverFadeTheSound()
    {
        float unscaled = 1f;
        float volume = 1f;
        float written = 1f;
        for (int frame = 0; frame < 2000; frame++)
        {
            float factor = frame < 1000 ? 0.5f : 0.8f;
            unscaled = ScaledVolume.BaseOf(frame == 0, volume, unscaled, written);
            volume = written = unscaled * factor;
            Assert.That(volume, Is.EqualTo(factor), "frame " + frame);
        }
    }
}
