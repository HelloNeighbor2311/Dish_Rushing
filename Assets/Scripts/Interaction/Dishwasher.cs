using System;
using System.Collections.Generic;
using UnityEngine;

public class Dishwasher : MonoBehaviour, IInteractable
{
    [SerializeField] private int bowlCapacity = 30;
    [SerializeField, Min(1)] private int rackCapacity = 4;
    private readonly Queue<bool> ready = new Queue<bool>();
    public int ReadyCount => ready.Count;
    public int RackCapacity => rackCapacity;
    public bool RackFull => ReadyCount >= rackCapacity;
    public int FreeDirtySlots => bowlCapacity - DirtyBowls;
    [SerializeField, Range(0f, 1f)] private float passRatio = 0.9f;
    [SerializeField] private int dirtSpots = 4;

    private readonly System.Random random = new System.Random();
    private BowlWash current;
    public const int BowlsPerDose = 2;
    public int SoapLeft { get; private set; }

    /// <summary>Bowls waiting in the machine, including the one being scrubbed.</summary>
    public int DirtyBowls { get; private set; }

    /// <summary>Dirt of the bowl being scrubbed; kept while the screen is closed. Null when empty.</summary>
    public BowlWash CurrentWash
    {
        get
        {
            if (current == null && DirtyBowls > 0)
            {
                current = new BowlWash(DirtMask.Generate(random, dirtSpots));
            }
            return current;
        }
    }
    public DirtMask CurrentMask => CurrentWash?.Mask;

    public event Action DishLoaded;

    public bool CanInteract(PlayerInteractor player)
    {
        return player != null && !DishWashingMode.IsOpen && player.CleanBowls == 0 &&
            (player.HasDish || DirtyBowls > 0 || ReadyCount > 0);
    }

    public void Interact(PlayerInteractor player)
    {
        if (!CanInteract(player)) return;

        // Unload everything the player carries, or nothing if it would overflow the machine.
        if (player.HasDish && DirtyBowls + player.CarriedBowls <= bowlCapacity)
        {
            while (player.HasDish)
            {
                var stack = player.RemoveDish();
                DirtyBowls += stack.BowlCount;
                Destroy(stack.gameObject);
                DishLoaded?.Invoke();
            }
        }

        if (ReadyCount > 0 && (RackFull || DirtyBowls == 0))
            TakeReady(player);
        else if (DirtyBowls > 0)
        {
            DishWashingMode.Open(player, this);
        }
    }

    public void TakeReady(PlayerInteractor player)
    {
        while (ReadyCount > 0 && player.TakeCleanBowl(ready.Peek())) ready.Dequeue();
    }

    public void PumpSoap()
    {
        if (SoapLeft == 0) SoapLeft = BowlsPerDose;
    }

    public bool StartScrubbing()
    {
        var bowl = CurrentWash;
        if (bowl == null || RackFull) return false;
        if (!bowl.Soaped && SoapLeft > 0)
        {
            SoapLeft--;
            bowl.ApplySoap();
        }
        return true;
    }

    public WashResult SubmitBowl()
    {
        if (DirtyBowls == 0 || RackFull) return WashResult.NeedsWork;
        var result = CurrentWash.Grade(passRatio);
        if (result == WashResult.NeedsWork) return result;
        bool accepted = result != WashResult.Rejected;
        if (accepted) ready.Enqueue(result == WashResult.Perfect);
        DirtyBowls--;
        current = null;
        GameManager.Instance?.BowlWashed(accepted);
        return result;
    }
}
