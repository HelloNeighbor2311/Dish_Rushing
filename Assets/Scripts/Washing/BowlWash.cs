using UnityEngine;

public enum BowlQuality { Standard, Perfect }
public enum WashOutcome { None, OutputFull, Rejected, NeedsMore, Standard, Perfect }

/// <summary>Washing state of one bowl, retained by the station when the screen closes.</summary>
public sealed class BowlWash
{
    public const float DryCleanLimit = 0.39f;
    public const double MinimumRinse = 1.00;
    public const double PerfectRinseEnd = 1.20;

    public DirtMask Mask { get; }
    public bool HasSoap { get; private set; }
    public bool IsRinsed { get; private set; }
    public bool IsPerfectRinse { get; private set; }

    public BowlWash(DirtMask mask) => Mask = mask;

    public bool Scrub(Vector2 point, float radius, int strength, float spacing, bool startStroke, bool soapAvailable)
    {
        float limit = HasSoap || soapAvailable ? 1f : DryCleanLimit;
        bool changed = startStroke
            ? Mask.BeginStroke(point, radius, strength, limit)
            : Mask.ContinueStroke(point, radius, strength, spacing, limit);
        if (!changed) return false;

        HasSoap |= soapAvailable;
        IsRinsed = false;
        IsPerfectRinse = false;
        return true;
    }

    public void Rinse(double duration)
    {
        if (duration < MinimumRinse) return;
        IsRinsed = true;
        IsPerfectRinse |= duration <= PerfectRinseEnd;
    }

    public float EffectiveCleanRatio => HasSoap && IsRinsed
        ? Mask.CleanRatio : Mathf.Min(Mask.CleanRatio, DryCleanLimit);

    public WashOutcome Score(float passRatio) =>
        Classify(Mask.CleanRatio, Mask.IsClean, HasSoap, IsRinsed, IsPerfectRinse, passRatio);

    public static WashOutcome Classify(float cleanRatio, bool fullyClean, bool hasSoap, bool rinsed,
        bool perfectRinse, float passRatio)
    {
        if (!hasSoap || !rinsed || cleanRatio < 0.4f) return WashOutcome.Rejected;
        if (cleanRatio < passRatio) return WashOutcome.NeedsMore;
        return fullyClean && perfectRinse ? WashOutcome.Perfect : WashOutcome.Standard;
    }
}
