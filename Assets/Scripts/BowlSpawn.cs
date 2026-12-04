using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BowlSpawn : MonoBehaviour
{
    public List<BowlSO> bowlSOs;
    public List<Transform> spawnPositions;
    public GameObject dishese;
    [SerializeField] private int spawnCount;
    [SerializeField] private bool infiniteSpawn;
    [SerializeField, Min(0.1f)] private float initialSpawnInterval = 2f;
    [SerializeField, Min(0.1f)] private float minSpawnInterval = 2f;
    [SerializeField, Min(1)] private int maxActiveDirtyStacks = 12;

    private readonly Dictionary<Transform, DishPickup> activeSlotOccupants = new Dictionary<Transform, DishPickup>();
    private readonly Dictionary<DishPickup, Transform> occupantSlots = new Dictionary<DishPickup, Transform>();
    private WeightedBowlEntry[] weightedBowls;
    private CountDownTime shiftTimer;
    private bool held;
    private bool started;

    public int ActiveStackCount => activeSlotOccupants.Count;
    public int FreeSlotCount => spawnPositions == null ? 0 : Mathf.Max(0, spawnPositions.Count - activeSlotOccupants.Count);

    public void Configure(LevelConfigSO config)
    {
        if (config == null) return;
        infiniteSpawn = config.infiniteSpawn;
        spawnCount = config.finiteSpawnCount;
        initialSpawnInterval = Mathf.Max(0.1f, config.initialSpawnInterval);
        minSpawnInterval = Mathf.Clamp(config.minSpawnInterval, 0.1f, initialSpawnInterval);
        maxActiveDirtyStacks = Mathf.Max(1, config.maxActiveDirtyStacks);
        weightedBowls = config.bowlWeights;
    }

    private void Awake()
    {
        shiftTimer = FindFirstObjectByType<CountDownTime>();
    }

    private void Start()
    {
        if (!held) BeginSpawning();
    }

    /// <summary>Delays the timed spawning until Release. Call before Start (e.g. from another Awake).</summary>
    public void Hold() { held = true; }

    public void Release()
    {
        held = false;
        if (isActiveAndEnabled) BeginSpawning();
    }

    /// <summary>Spawns one stack right away. Returns null when no spawn position is left.</summary>
    public DishPickup SpawnNow()
    {
        return SpawnBowlAtFreeSlot(bowlSOs);
    }

    public int SpawnBurst(int count, int minBowlCount = 1)
    {
        if (count <= 0 || spawnPositions == null || bowlSOs == null || bowlSOs.Count == 0 || dishese == null)
            return 0;

        PruneMissingOccupants();
        int freeSlots = FreeSlotCount;
        int availableCap = Mathf.Max(0, maxActiveDirtyStacks - activeSlotOccupants.Count);
        int toSpawn = Mathf.Min(count, freeSlots, availableCap);
        if (toSpawn <= 0) return 0;

        var candidates = new List<BowlSO>();
        foreach (BowlSO b in bowlSOs)
        {
            if (b != null && b.bowlCount >= minBowlCount)
                candidates.Add(b);
        }
        if (candidates.Count == 0) candidates = bowlSOs;

        int spawned = 0;
        for (int i = 0; i < toSpawn; i++)
        {
            if (SpawnBowlAtFreeSlot(candidates) != null)
                spawned++;
        }
        return spawned;
    }

    /// <summary>Place an exact bowl budget, keeping unplaced bowls with the caller when tables are full.</summary>
    public int SpawnExactBowls(int count)
    {
        if (count <= 0 || bowlSOs == null || dishese == null) return 0;
        PruneMissingOccupants();
        int spawned = 0;
        while (spawned < count && FreeSlotCount > 0 && ActiveStackCount < maxActiveDirtyStacks)
        {
            BowlSO chosen = null;
            foreach (var candidate in bowlSOs)
                if (candidate != null && candidate.bowlCount > 0 &&
                    (chosen == null || candidate.bowlCount > chosen.bowlCount)) chosen = candidate;
            if (chosen == null) break;
            int stackCount = Mathf.Min(chosen.bowlCount, count - spawned);
            // Use the matching stack sprite whenever the scene has it.
            foreach (var candidate in bowlSOs)
                if (candidate != null && candidate.bowlCount == stackCount) { chosen = candidate; break; }
            if (SpawnBowlAtFreeSlot(null, chosen, stackCount) == null) break;
            spawned += stackCount;
        }
        return spawned;
    }

    private void BeginSpawning()
    {
        if (started) return;
        started = true;
        StartCoroutine(SpawnBowl());
    }

    private IEnumerator SpawnBowl()
    {
        while (ShouldContinueSpawning())
        {
            yield return new WaitForSeconds(CurrentSpawnInterval());
            if (!ShouldContinueSpawning()) yield break;

            PruneMissingOccupants();
            if (activeSlotOccupants.Count < maxActiveDirtyStacks && FreeSlotCount > 0)
            {
                BowlSO chosen = PickBowl();
                if (chosen != null)
                    SpawnBowlAtFreeSlot(null, chosen);
            }
        }
    }

    private bool ShouldContinueSpawning()
    {
        if (GameManager.Instance != null && GameManager.Instance.ShiftEnded) return false;
        if (shiftTimer != null && shiftTimer.TimeRemaining <= 0f) return false;
        return infiniteSpawn || spawnCount > 0;
    }

    private float CurrentSpawnInterval()
    {
        if (!infiniteSpawn || shiftTimer == null || shiftTimer.totalTime <= 0.01f)
            return initialSpawnInterval;

        float elapsed = Mathf.Max(0f, shiftTimer.totalTime - shiftTimer.TimeRemaining);
        if (elapsed >= 100f) return minSpawnInterval;
        if (elapsed >= 50f) return Mathf.Lerp(initialSpawnInterval, minSpawnInterval, 0.5f);
        return initialSpawnInterval;
    }

    private BowlSO PickBowl()
    {
        if (weightedBowls != null && weightedBowls.Length > 0)
        {
            float total = 0f;
            for (int i = 0; i < weightedBowls.Length; i++)
            {
                if (weightedBowls[i].bowl != null && weightedBowls[i].weight > 0f)
                    total += weightedBowls[i].weight;
            }
            if (total > 0f)
            {
                float roll = Random.Range(0f, total);
                float acc = 0f;
                for (int i = 0; i < weightedBowls.Length; i++)
                {
                    if (weightedBowls[i].bowl == null || weightedBowls[i].weight <= 0f) continue;
                    acc += weightedBowls[i].weight;
                    if (roll <= acc) return weightedBowls[i].bowl;
                }
            }
        }
        if (bowlSOs == null || bowlSOs.Count == 0) return null;
        return bowlSOs[Random.Range(0, bowlSOs.Count)];
    }

    private DishPickup SpawnBowlAtFreeSlot(List<BowlSO> sourceList, BowlSO forcedBowl = null, int exactCount = 0)
    {
        if (spawnPositions == null || spawnPositions.Count == 0 || dishese == null) return null;

        PruneMissingOccupants();
        var freeSlots = new List<Transform>();
        foreach (Transform pos in spawnPositions)
        {
            if (pos != null && !activeSlotOccupants.ContainsKey(pos))
                freeSlots.Add(pos);
        }
        if (freeSlots.Count == 0) return null;

        BowlSO bowl = forcedBowl;
        if (bowl == null)
        {
            if (sourceList == null || sourceList.Count == 0) return null;
            bowl = sourceList[Random.Range(0, sourceList.Count)];
        }
        if (bowl == null) return null;

        Transform spawnPos = freeSlots[Random.Range(0, freeSlots.Count)];
        GameObject dishes = Instantiate(dishese, spawnPos);
        DishPickup pickup = dishes.GetComponent<DishPickup>();
        pickup.Setup(bowl, exactCount > 0 ? exactCount : bowl.bowlCount);

        activeSlotOccupants[spawnPos] = pickup;
        occupantSlots[pickup] = spawnPos;
        pickup.PickedUp += OnDishPickedUp;

        if (!infiniteSpawn)
            spawnCount--;
        return pickup;
    }

    private void OnDishPickedUp(DishPickup pickup)
    {
        if (pickup == null) return;
        pickup.PickedUp -= OnDishPickedUp;
        if (occupantSlots.TryGetValue(pickup, out Transform slot))
        {
            occupantSlots.Remove(pickup);
            if (activeSlotOccupants.TryGetValue(slot, out DishPickup current) && current == pickup)
                activeSlotOccupants.Remove(slot);
        }
    }

    private void PruneMissingOccupants()
    {
        List<Transform> stale = null;
        foreach (var kvp in activeSlotOccupants)
        {
            if (kvp.Value == null || !kvp.Value.gameObject.activeInHierarchy)
            {
                if (stale == null) stale = new List<Transform>();
                stale.Add(kvp.Key);
            }
        }
        if (stale == null) return;
        foreach (Transform slot in stale)
        {
            if (activeSlotOccupants.TryGetValue(slot, out DishPickup dish) && dish != null)
            {
                dish.PickedUp -= OnDishPickedUp;
                occupantSlots.Remove(dish);
            }
            activeSlotOccupants.Remove(slot);
        }
    }
}
