using System;
using UnityEngine;

public enum ShiftMode
{
    Regular,
    RushHour,
    Hell
}

[Serializable]
public struct WeightedBowlEntry
{
    public BowlSO bowl;
    [Min(0.01f)] public float weight;
}

[Serializable]
public struct CustomerBehaviorConfig
{
    [Min(0.1f)] public float walkSpeed;
    [Range(0f, 1f)] public float idleChance;
    public Vector2 idleSeconds;
    public Vector2 seatedSeconds;
    [Range(0f, 1f)] public float stayUntilEndChance;
}

/// <summary>Data-driven configuration for a playable shift (Regular or Rush-hour).</summary>
[CreateAssetMenu(menuName = "ScriptableObject/Level Config")]
public sealed class LevelConfigSO : ScriptableObject
{
    [Header("Identity")]
    public string levelId = "regular";
    public string displayName = "Ca Thường";
    public ShiftMode mode = ShiftMode.Regular;

    [Header("Timer & UI")]
    [Min(10f)] public float durationSeconds = 120f;
    public bool useRushTimerSkin;
    public string timerBadgeText = "";

    [Header("Win / Lose Rules")]
    public bool shiftEndsOnQuota = true;
    [Min(0)] public int requiredCleanBowls = 10;
    [Min(0)] public int targetWinMoney = 0;
    [Min(0)] public int twoStarMoney = 130;
    [Min(0)] public int threeStarMoney = 180;
    [Min(0)] public int allowedMistakes = 3;

    [Header("Bowl Spawning")]
    public bool infiniteSpawn;
    [Min(0)] public int finiteSpawnCount = 10;
    [Min(0.1f)] public float initialSpawnInterval = 2.0f;
    [Min(0.1f)] public float minSpawnInterval = 2.0f;
    [Min(1)] public int maxActiveDirtyStacks = 12;
    public WeightedBowlEntry[] bowlWeights;

    [Header("NPC & Events")]
    [Min(0.1f)] public float customerSpawnInterval = 5.0f;
    public CustomerBehaviorConfig customerBehavior = new CustomerBehaviorConfig
    {
        walkSpeed = 2.0f,
        idleChance = 0.35f,
        idleSeconds = new Vector2(1f, 3f),
        seatedSeconds = new Vector2(8f, 18f),
        stayUntilEndChance = 0.25f
    };

    [Min(0f)] public float ownerGlobalCooldown = 6f;
    [Min(0f)] public float ownerPerKindCooldown = 15f;
    [Min(1)] public int ownerPileUpThreshold = 12;
    [Min(0f)] public float ownerTimeLowSeconds = 20f;

    public float[] chefOfferAtSeconds = { 20f, 70f, 120f };
    [Min(1f)] public float chefStaminaRecovery = 40f;
    public bool enableRushWaveEvents;

    [Header("Tutorial & Audio")]
    public bool skipTutorial;
    public MusicTrackConfigSO bgmTrack;
    public AudioClip ambientBedClip;
    public bool enableRushAmbience;

    [Header("Hell")]
    public bool chefHelpEnabled = true;
    [Min(0.1f)] public float carryingStaminaMultiplier = 1f;
    public Vector2Int hellInitialBowls = new Vector2Int(18, 20);
    public AudioClip hellWarningClip;
}
