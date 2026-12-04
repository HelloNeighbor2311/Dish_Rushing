using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Shift state: money and how many spawned bowls are still unwashed.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    private TutorialController tutorial;
    private CountDownTime shiftTimer;

    [SerializeField] private int cleanReward = 5;
    [SerializeField, Min(0)] private int perfectReward = 7;
    [SerializeField] private int dirtyPenalty = 3;
    [SerializeField, Min(0)] private int brokenPenalty = 3;

    public event Action onGamePause;
    public event Action onGameUnPause;
    public int Money { get; private set; }
    public int CleanBowls { get; private set; }
    public int BowlsToWash { get; private set; }
    public int BrokenBowls { get; private set; }
    public int RejectedBowls { get; private set; }
    public int PendingDelivery { get; private set; }
    public int DeliveredBowls { get; private set; }
    public int BonusPerBowl { get; private set; }
    public int TotalMistakes => BrokenBowls + RejectedBowls;
    public bool ShiftEnded { get; private set; }
    public bool CanPlay => !ShiftEnded && Time.timeScale > 0f &&
        (shiftTimer == null || shiftTimer.TimeRemaining > 0f);

    public event Action Changed;
    /// <summary>Raised after a bowl is scored; true when it was clean.</summary>
    public event Action<bool> BowlWashedEvent;
    /// <summary>Raised with the number of bowls that just broke (never 0).</summary>
    public event Action<int> BowlBrokenEvent;
    public event Action<int> BowlsDelivered;

    private void Awake()
    {
        Instance = this;
    }
    private void Start()
    {
        tutorial = FindFirstObjectByType<TutorialController>();
        shiftTimer = FindFirstObjectByType<CountDownTime>();
        if (GameInput.instance != null) GameInput.instance.PausePressed += OnPausePressed;
    }

    private void OnDestroy()
    {
        if (GameInput.instance != null)
            GameInput.instance.PausePressed -= OnPausePressed;

        if (Instance == this)
            Instance = null;
    }

    private void OnPausePressed()
    {
        if (ShiftEnded || DishWashingMode.IsOpen || DialogueBox.IsOpen || (tutorial != null && tutorial.IsReadingBook)) return;
        PauseUnpauseGame();
    }

    public void BowlsSpawned(int count)
    {
        BowlsToWash += count;
        Changed?.Invoke();
    }

    /// <summary>Records one scored bowl. The reward is paid upon delivery.</summary>
    public int BowlWashed(bool clean)
    {
        int before = Money;
        if (clean)
        {
            CleanBowls++;
            PendingDelivery++;
        }
        else
        {
            RejectedBowls++;
            Money = Mathf.Max(0, Money - dirtyPenalty);
        }
        BowlsToWash = Mathf.Max(0, BowlsToWash - 1);
        Changed?.Invoke();
        BowlWashedEvent?.Invoke(clean);
        return Money - before;
    }

    public bool Deliver(IReadOnlyList<BowlQuality> bowls)
    {
        if (!CanPlay || bowls == null || bowls.Count == 0 || bowls.Count > PendingDelivery) return false;

        int count = bowls.Count;
        int reward = 0;
        foreach (var quality in bowls)
            reward += (quality == BowlQuality.Perfect ? perfectReward : cleanReward) + BonusPerBowl;

        PendingDelivery -= count;
        DeliveredBowls += count;
        Money += reward;
        Changed?.Invoke();
        BowlsDelivered?.Invoke(count);
        return true;
    }

    public void SetBonusPerBowl(int bonus)
    {
        int clamped = Mathf.Max(0, bonus);
        if (BonusPerBowl == clamped) return;
        BonusPerBowl = clamped;
        Changed?.Invoke();
    }

    public void BowlBroken(int count = 1, int cleanCount = 0)
    {
        count = Mathf.Max(0, count);
        if (count == 0) return;

        BrokenBowls += count;
        cleanCount = Mathf.Clamp(cleanCount, 0, count);
        PendingDelivery = Mathf.Max(0, PendingDelivery - cleanCount);
        Money = Mathf.Max(0, Money - brokenPenalty * count);
        BowlsToWash = Mathf.Max(0, BowlsToWash - (count - cleanCount));
        Changed?.Invoke();
        BowlBrokenEvent?.Invoke(count);
    }

    public void MarkShiftEnded() => ShiftEnded = true;

    public void ResetShiftScore()
    {
        Money = 0;
        CleanBowls = 0;
        BowlsToWash = 0;
        PendingDelivery = 0;
        DeliveredBowls = 0;
        BrokenBowls = 0;
        RejectedBowls = 0;
        BonusPerBowl = 0;
        ShiftEnded = false;
        Changed?.Invoke();
    }

    public void PauseUnpauseGame()
    {
        if(Time.timeScale >= 1.0f)
        {
            PauseGame();
        }
        else
        {
            UnPauseGame();
        }
    }
    public void PauseGame()
    {
        Time.timeScale = 0.0f;
        onGamePause?.Invoke();
    }
    public void UnPauseGame()
    {
        Time.timeScale = 1.0f;
        onGameUnPause?.Invoke();
    }
}
