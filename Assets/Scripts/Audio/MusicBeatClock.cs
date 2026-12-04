using System;
using UnityEngine;

/// <summary>
/// Pure C# beat clock logic supporting monotonic sample wraparound, sub-buffer dspTime
/// interpolation, and single-consumption per beat index within a fixed tolerance window.
/// </summary>
public sealed class BeatClockState
{
    public const double BeatToleranceSec = 0.120;

    private int trackedClipSamples;
    private int trackedFrequency;
    private int prevTimeSamples;
    private long accumulatedSamples;
    private double lastSyncDspTime;
    private long lastConsumedBeatIndex = long.MinValue;
    private float bpm = 120f;
    private float firstBeatOffsetSec;
    private double songTime;

    public double SongTime => songTime;
    public long LastConsumedBeatIndex => lastConsumedBeatIndex;
    public float Bpm => bpm;

    public void ConfigureTrack(int clipSamples, int frequency, int initialSamples, double dspTime, float trackBpm, float offsetSec, bool resetAccumulation)
    {
        bpm = Mathf.Max(30f, trackBpm);
        firstBeatOffsetSec = Mathf.Max(0f, offsetSec);
        trackedClipSamples = Mathf.Max(0, clipSamples);
        trackedFrequency = Mathf.Max(1, frequency);

        if (resetAccumulation)
        {
            prevTimeSamples = Mathf.Max(0, initialSamples);
            accumulatedSamples = prevTimeSamples;
            lastSyncDspTime = dspTime;
            lastConsumedBeatIndex = long.MinValue;
            songTime = (double)accumulatedSamples / trackedFrequency;
        }
    }

    public void ResyncPauseState(int currentSamples, double dspTime)
    {
        prevTimeSamples = Mathf.Max(0, currentSamples);
        lastSyncDspTime = dspTime;
    }

    public double UpdateFromSamples(int currentSamples, double dspTime, bool isPlaying)
    {
        if (trackedFrequency <= 0)
        {
            songTime = Math.Max(0.0, dspTime - lastSyncDspTime);
            return songTime;
        }

        if (!isPlaying)
        {
            songTime = (double)accumulatedSamples / trackedFrequency;
            return songTime;
        }

        if (currentSamples < prevTimeSamples && trackedClipSamples > 0)
        {
            accumulatedSamples += Math.Max(0, trackedClipSamples - prevTimeSamples) + currentSamples;
            prevTimeSamples = currentSamples;
            lastSyncDspTime = dspTime;
        }
        else if (currentSamples > prevTimeSamples)
        {
            accumulatedSamples += currentSamples - prevTimeSamples;
            prevTimeSamples = currentSamples;
            lastSyncDspTime = dspTime;
        }

        double subBufferSec = Math.Clamp(dspTime - lastSyncDspTime, 0.0, 0.05);
        songTime = (double)accumulatedSamples / trackedFrequency + subBufferSec;
        return songTime;
    }

    public void UpdateFallback(double deltaDsp, float fallbackBpm)
    {
        bpm = Mathf.Max(30f, fallbackBpm);
        firstBeatOffsetSec = 0f;
        if (deltaDsp > 0.0) songTime += deltaDsp;
    }

    public void ResetBeatConsumption()
    {
        lastConsumedBeatIndex = long.MinValue;
    }

    public bool IsOnBeat(out float accuracy)
    {
        accuracy = 0f;
        double beatInterval = 60.0 / Math.Max(30f, bpm);
        double effectiveTime = songTime - firstBeatOffsetSec;
        if (effectiveTime < -BeatToleranceSec) return false;

        long nearestBeatIndex = (long)Math.Round(effectiveTime / beatInterval);
        if (nearestBeatIndex < 0 || nearestBeatIndex == lastConsumedBeatIndex) return false;

        double absDelta = Math.Abs(effectiveTime - nearestBeatIndex * beatInterval);
        if (absDelta > BeatToleranceSec) return false;

        accuracy = (float)(1.0 - absDelta / BeatToleranceSec);
        return true;
    }

    public bool TryConsumeCurrentBeat()
    {
        double beatInterval = 60.0 / Math.Max(30f, bpm);
        double effectiveTime = songTime - firstBeatOffsetSec;
        long nearestBeatIndex = (long)Math.Round(effectiveTime / beatInterval);
        if (nearestBeatIndex < 0 || nearestBeatIndex == lastConsumedBeatIndex) return false;

        double absDelta = Math.Abs(effectiveTime - nearestBeatIndex * beatInterval);
        if (absDelta > BeatToleranceSec) return false;

        lastConsumedBeatIndex = nearestBeatIndex;
        return true;
    }
}

/// <summary>Tracks the active BGM AudioSource beat phase for DishWashingView and VFX.</summary>
public sealed class MusicBeatClock : MonoBehaviour
{
    [SerializeField] private float fallbackBpm = 120f;

    private readonly BeatClockState state = new BeatClockState();
    private AudioSource activeSource;
    private AudioClip trackedClip;
    private MusicTrackConfigSO activeTrack;
    private double lastFallbackDspTime;
    private bool wasPlaying;

    public double SongTime => state.SongTime;

    private void OnEnable()
    {
        lastFallbackDspTime = AudioSettings.dspTime;
        HookAudioManager();
        SyncInitialTrack();
    }

    private void OnDisable()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.OnActiveMusicChanged -= HandleActiveMusicChanged;
            AudioManager.Instance.OnTrackMetadataUpdated -= HandleTrackMetadataUpdated;
        }
    }

    private void HookAudioManager()
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.OnActiveMusicChanged -= HandleActiveMusicChanged;
        AudioManager.Instance.OnActiveMusicChanged += HandleActiveMusicChanged;
        AudioManager.Instance.OnTrackMetadataUpdated -= HandleTrackMetadataUpdated;
        AudioManager.Instance.OnTrackMetadataUpdated += HandleTrackMetadataUpdated;
    }

    private void SyncInitialTrack()
    {
        if (AudioManager.Instance == null) return;
        activeSource = AudioManager.Instance.ActiveMusicSource;
        activeTrack = AudioManager.Instance.CurrentTrack;
        if (activeSource != null && activeSource.clip != null)
        {
            trackedClip = activeSource.clip;
            float bpm = activeTrack != null ? activeTrack.bpm : fallbackBpm;
            float offset = activeTrack != null ? activeTrack.firstBeatOffsetSec : 0f;
            state.ConfigureTrack(trackedClip.samples, trackedClip.frequency, activeSource.timeSamples, AudioSettings.dspTime, bpm, offset, true);
            wasPlaying = activeSource.isPlaying;
        }
    }

    private void HandleActiveMusicChanged(AudioSource source, MusicTrackConfigSO track)
    {
        activeSource = source;
        activeTrack = track;
        AudioClip newClip = source != null ? source.clip : null;
        if (newClip != null && newClip != trackedClip)
        {
            trackedClip = newClip;
            float bpm = track != null ? track.bpm : fallbackBpm;
            float offset = track != null ? track.firstBeatOffsetSec : 0f;
            state.ConfigureTrack(trackedClip.samples, trackedClip.frequency, source.timeSamples, AudioSettings.dspTime, bpm, offset, true);
            wasPlaying = source.isPlaying;
        }
        else if (track != null && trackedClip != null)
        {
            state.ConfigureTrack(trackedClip.samples, trackedClip.frequency, 0, AudioSettings.dspTime, track.bpm, track.firstBeatOffsetSec, false);
        }
    }

    private void HandleTrackMetadataUpdated(MusicTrackConfigSO track)
    {
        activeTrack = track;
        if (track != null && trackedClip != null)
            state.ConfigureTrack(trackedClip.samples, trackedClip.frequency, 0, AudioSettings.dspTime, track.bpm, track.firstBeatOffsetSec, false);
    }

    private void Update()
    {
        if (AudioManager.Instance != null && activeSource == null)
        {
            HookAudioManager();
            SyncInitialTrack();
        }

        double dspNow = AudioSettings.dspTime;
        if (activeSource != null && trackedClip != null)
        {
            bool playing = activeSource.isPlaying && !AudioListener.pause;
            if (playing && !wasPlaying)
                state.ResyncPauseState(activeSource.timeSamples, dspNow);
            wasPlaying = playing;
            state.UpdateFromSamples(activeSource.timeSamples, dspNow, playing);
        }
        else
        {
            double delta = Math.Max(0.0, dspNow - lastFallbackDspTime);
            lastFallbackDspTime = dspNow;
            if (!AudioListener.pause)
                state.UpdateFallback(delta, fallbackBpm);
        }
    }

    public void ResetBeatConsumption() => state.ResetBeatConsumption();

    public bool IsOnBeat(out float accuracy)
    {
        if (AudioListener.pause || (activeSource != null && !activeSource.isPlaying))
        {
            accuracy = 0f;
            return false;
        }
        return state.IsOnBeat(out accuracy);
    }

    public bool TryConsumeCurrentBeat()
    {
        if (AudioListener.pause || (activeSource != null && !activeSource.isPlaying))
            return false;
        return state.TryConsumeCurrentBeat();
    }
}
