using NUnit.Framework;

public class MusicBeatClockTests
{
    [Test]
    public void BeatClockState_DetectsBeatWithin120MsToleranceAt128Bpm()
    {
        var clock = new BeatClockState();
        const int freq = 44100;
        const int clipSamples = 44100 * 60; // 60s
        clock.ConfigureTrack(clipSamples, freq, 0, 10.0, 128f, 0f, true);

        // Exact beat 1 is at 0.46875s -> ~20672 samples
        int beat1Samples = (int)(0.46875 * freq);
        clock.UpdateFromSamples(beat1Samples, 10.0, true);
        Assert.IsTrue(clock.IsOnBeat(out float acc));
        Assert.Greater(acc, 0.9f);

        // Half-beat (~0.234s) is outside +-120ms tolerance
        int midSamples = (int)(0.234375 * freq);
        clock.ConfigureTrack(clipSamples, freq, midSamples, 10.0, 128f, 0f, true);
        clock.UpdateFromSamples(midSamples, 10.0, true);
        Assert.IsFalse(clock.IsOnBeat(out _));
    }

    [Test]
    public void BeatClockState_ConsumesOncePerBeatAndResetsOnDemand()
    {
        var clock = new BeatClockState();
        const int freq = 44100;
        clock.ConfigureTrack(freq * 60, freq, (int)(0.46875 * freq), 1.0, 128f, 0f, true);

        Assert.IsTrue(clock.IsOnBeat(out _));
        Assert.IsTrue(clock.TryConsumeCurrentBeat());
        Assert.IsFalse(clock.IsOnBeat(out _));
        Assert.IsFalse(clock.TryConsumeCurrentBeat());

        clock.ResetBeatConsumption();
        Assert.IsTrue(clock.IsOnBeat(out _));
    }

    [Test]
    public void BeatClockState_AccumulatesMonotonicallyAcrossLoopWraparound()
    {
        var clock = new BeatClockState();
        const int freq = 44100;
        const int clipSamples = 44100 * 10; // 10s clip
        clock.ConfigureTrack(clipSamples, freq, clipSamples - 100, 5.0, 128f, 0f, true);

        double tBefore = clock.SongTime;
        // Wrap around from (clipSamples - 100) to 200 (+300 samples total)
        double tAfter = clock.UpdateFromSamples(200, 5.0, true);

        Assert.Greater(tAfter, tBefore);
        Assert.AreEqual((double)(clipSamples + 200) / freq, tAfter, 0.0001);
    }
}
