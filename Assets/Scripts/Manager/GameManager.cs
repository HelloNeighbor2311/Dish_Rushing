using System;
using UnityEngine;

/// <summary>Shift state: money and how many spawned bowls are still unwashed.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    private TutorialController tutorial;

    [SerializeField] private int cleanReward = 5;
    [SerializeField, Min(0)] private int perfectBonus = 2;
    [SerializeField] private int dirtyPenalty = 3;
    [SerializeField, Min(0)] private int brokenPenalty = 3;

    public event Action onGamePause;
    public event Action onGameUnPause;
    public int Money { get; private set; }
    public int BowlsToWash { get; private set; }
    public int BrokenBowls { get; private set; }
    public int RejectedBowls { get; private set; }
    public int Losses => BrokenBowls + RejectedBowls;
    public int WaitingForDelivery { get; private set; }
    public int Delivered { get; private set; }
    public event Action DeliveryCompleted;
    public event Action LossRecorded;

    public event Action Changed;
    /// <summary>Raised after a bowl is scored; true when it was clean.</summary>
    public event Action<bool> BowlWashedEvent;
    /// <summary>Raised with the number of bowls that just broke (never 0).</summary>
    public event Action<int> BowlBrokenEvent;

    private void Awake()
    {
        Instance = this;
    }
    private void Start()
    {
        tutorial = FindFirstObjectByType<TutorialController>();
        GameInput.instance.PausePressed += OnPausePressed;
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
        if (DialogueBox.IsOpen || (tutorial != null && tutorial.IsReadingBook)) return;
        PauseUnpauseGame();
    }

    public void BowlsSpawned(int count)
    {
        BowlsToWash += count;
        Changed?.Invoke();
    }

    /// Records a bowl leaving the dirty queue. Accepted bowls are paid for at the shelf.
    public int BowlWashed(bool clean)
    {
        int before = Money;
        if (clean) WaitingForDelivery++;
        else
        {
            RejectedBowls++;
            Money = Mathf.Max(0, Money - dirtyPenalty);
        }
        BowlsToWash = Mathf.Max(0, BowlsToWash - 1);
        Changed?.Invoke();
        BowlWashedEvent?.Invoke(clean);
        if (!clean) LossRecorded?.Invoke();
        return Money - before;
    }

    public void DeliverBowls(int count, int perfectCount)
    {
        if (count <= 0 || count > WaitingForDelivery) return;
        WaitingForDelivery -= count;
        Delivered += count;
        Money += count * cleanReward + Mathf.Clamp(perfectCount, 0, count) * perfectBonus;
        Changed?.Invoke();
        DeliveryCompleted?.Invoke();
    }

    public void BowlBroken(int count = 1, bool alreadyWashed = false)
    {
        count = Mathf.Max(0, count);
        if (count == 0) return;

        BrokenBowls += count;
        Money = Mathf.Max(0, Money - brokenPenalty * count);
        // Broken bowls leave the unwashed inventory, keeping HUD counts consistent.
        if (alreadyWashed) WaitingForDelivery = Mathf.Max(0, WaitingForDelivery - count);
        else BowlsToWash = Mathf.Max(0, BowlsToWash - count);
        Changed?.Invoke();
        BowlBrokenEvent?.Invoke(count);
        LossRecorded?.Invoke();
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
