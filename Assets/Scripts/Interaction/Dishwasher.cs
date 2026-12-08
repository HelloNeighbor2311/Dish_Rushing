using System;
using System.Collections.Generic;
using UnityEngine;

public class Dishwasher : MonoBehaviour, IInteractable
{
    [SerializeField] private int bowlCapacity = 30;
    [SerializeField, Range(0f, 1f)] private float passRatio = 0.9f;
    [SerializeField] private int dirtSpots = 4;

    private const int CleanCapacity = 4;
    private const int SoapPerDose = 2;
    public const double SoapPourDuration = 0.64;
    private double soapPourStartedAt = double.NegativeInfinity;
    private readonly List<BowlQuality> waiting = new List<BowlQuality>(CleanCapacity);

    private readonly System.Random random = new System.Random();
    private BowlWash currentBowl;

    /// <summary>Bowls waiting in the machine, including the one being scrubbed.</summary>
    public int DirtyBowls { get; private set; }
    public int WaitingBowls => waiting.Count;
    public bool IsOutputFull => WaitingBowls >= CleanCapacity;
    public int SoapLeft { get; private set; }
    public float SoapPourProgress => Mathf.Clamp01((float)((Time.realtimeSinceStartupAsDouble - soapPourStartedAt) / SoapPourDuration));

    /// <summary>Dirt of the bowl being scrubbed; kept while the screen is closed. Null when empty.</summary>
    public DirtMask CurrentMask => CurrentBowl?.Mask;

    public BowlWash CurrentBowl
    {
        get
        {
            if (currentBowl == null && DirtyBowls > 0)
            {
                currentBowl = new BowlWash(DirtMask.Generate(random, dirtSpots));
            }
            return currentBowl;
        }
    }

    public event Action DishLoaded;

    public bool CanInteract(PlayerInteractor player)
    {
        return player != null && !player.HasCleanBowls && !DishWashingMode.IsOpen &&
            (player.HasDirtyDishes || DirtyBowls > 0 || IsOutputFull);
    }

    public void Interact(PlayerInteractor player)
    {
        if (!CanInteract(player)) return;

        // Unload everything the player carries, or nothing if it would overflow the machine.
        if (player.HasDirtyDishes && DirtyBowls + player.CarriedBowls <= bowlCapacity)
        {
            while (player.HasDirtyDishes)
            {
                DishPickup dish = player.RemoveDish();
                DirtyBowls += dish.BowlCount;
                Destroy(dish.gameObject);
                DishLoaded?.Invoke();
            }
        }

        if (DirtyBowls > 0 || IsOutputFull)
        {
            DishWashingMode.Open(player, this);
        }
    }

    public bool HasStackFor(PlayerInteractor player) => WaitingBowls > 0 && player != null && !player.HasDish;

    public bool CanCollect(PlayerInteractor player) => HasStackFor(player) && player.CanCarry(WaitingBowls);

    public bool TryCollect(PlayerInteractor player)
    {
        if (!CanCollect(player) || !player.TryCarryCleanBowls(waiting)) return false;
        waiting.Clear();
        return true;
    }

    public bool AddSoapDose()
    {
        if (CurrentBowl == null || SoapLeft > 0 || IsOutputFull) return false;
        soapPourStartedAt = Time.realtimeSinceStartupAsDouble;
        SoapLeft = SoapPerDose;
        return true;
    }

    public bool Scrub(Vector2 point, float radius, int strength, float spacing, bool startStroke)
    {
        var bowl = CurrentBowl;
        if (bowl == null || IsOutputFull || SoapPourProgress < 1f) return false;
        bool applySoap = !bowl.HasSoap && SoapLeft > 0;
        bool changed = bowl.Scrub(point, radius, strength, spacing, startStroke, applySoap);
        if (changed && applySoap) SoapLeft--;
        return changed;
    }

    public WashOutcome SubmitCurrentBowl(out int moneyChange)
    {
        moneyChange = 0;
        if (CurrentBowl == null || SoapPourProgress < 1f || (GameManager.Instance != null && !GameManager.Instance.CanPlay))
            return WashOutcome.None;
        if (IsOutputFull) return WashOutcome.OutputFull;

        WashOutcome outcome = CurrentBowl.Score(passRatio);
        if (outcome == WashOutcome.NeedsMore) return outcome;

        bool clean = outcome != WashOutcome.Rejected;
        if (clean) waiting.Add(outcome == WashOutcome.Perfect ? BowlQuality.Perfect : BowlQuality.Standard);
        DirtyBowls--;
        currentBowl = null;
        if (GameManager.Instance != null) moneyChange = GameManager.Instance.BowlWashed(clean);
        return outcome;
    }
}
