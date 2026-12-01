using UnityEngine;

public enum WashResult { NeedsWork, Rejected, Clean, Perfect }

/// <summary>Progress on one bowl. The station retains it when the player leaves the sink.</summary>
public sealed class BowlWash
{
    public const float RinseSeconds = 1f;
    public const float PerfectEnd = 1.2f;
    private const float MaxCleanBeforeRinse = 0.39f;
    public DirtMask Mask { get; }
    public bool Soaped { get; private set; }
    public bool Rinsed { get; private set; }
    private bool timedRinse;

    public BowlWash(DirtMask mask) { Mask = mask; }

    // Grease or soap still on the plate prevents a passing grade.
    public float CleanRatio => Soaped && Rinsed ? Mask.CleanRatio : Mathf.Min(MaxCleanBeforeRinse, Mask.CleanRatio);
    public int ScrubDirtFloor => Soaped ? 0 : Mathf.CeilToInt(byte.MaxValue * (1f - MaxCleanBeforeRinse));

    public void ApplySoap() => Soaped = true;

    public void Scrubbed()
    {
        Rinsed = false;
        timedRinse = false;
    }

    public void FinishRinse(float seconds)
    {
        Rinsed = Soaped && Mask.CleanRatio > 0f && seconds >= RinseSeconds;
        timedRinse = Rinsed && seconds <= PerfectEnd;
    }

    public WashResult Grade(float passRatio)
    {
        if (CleanRatio < 0.4f) return WashResult.Rejected;
        if (CleanRatio < passRatio) return WashResult.NeedsWork;
        return Mask.IsClean && timedRinse ? WashResult.Perfect : WashResult.Clean;
    }
}
