using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class BowlSpawnSlotTests
{
    [Test]
    public void BowlSpawn_SlotReleasedOnPickup_AndBurstRespectsCapacity()
    {
        var root = new GameObject("BowlSpawnTestRoot");
        try
        {
            var slotA = new GameObject("SlotA").transform;
            var slotB = new GameObject("SlotB").transform;
            var slotC = new GameObject("SlotC").transform;
            slotA.SetParent(root.transform);
            slotB.SetParent(root.transform);
            slotC.SetParent(root.transform);

            var dishPrefab = new GameObject("TestDishPrefab", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(DishPickup));
            dishPrefab.transform.SetParent(root.transform);

            var bowl1 = ScriptableObject.CreateInstance<BowlSO>();
            bowl1.bowlCount = 1;
            var bowl3 = ScriptableObject.CreateInstance<BowlSO>();
            bowl3.bowlCount = 3;

            var spawnerGo = new GameObject("Spawner", typeof(BowlSpawn));
            spawnerGo.transform.SetParent(root.transform);
            var spawner = spawnerGo.GetComponent<BowlSpawn>();
            spawner.Hold();
            spawner.dishese = dishPrefab;
            spawner.bowlSOs = new List<BowlSO> { bowl1, bowl3 };
            spawner.spawnPositions = new List<Transform> { slotA, slotB, slotC };

            var cfg = ScriptableObject.CreateInstance<LevelConfigSO>();
            cfg.infiniteSpawn = true;
            cfg.maxActiveDirtyStacks = 2;
            spawner.Configure(cfg);

            // SpawnNow fills slot 1
            DishPickup first = spawner.SpawnNow();
            Assert.IsNotNull(first);
            Assert.AreEqual(1, spawner.ActiveStackCount);
            Assert.AreEqual(2, spawner.FreeSlotCount);

            // Burst asks for 2 stacks >= 3 bowls, but maxActiveDirtyStacks = 2 allows only 1 more
            int burstSpawned = spawner.SpawnBurst(2, 3);
            Assert.AreEqual(1, burstSpawned);
            Assert.AreEqual(2, spawner.ActiveStackCount);

            // Simulate pickup via PlayerInteractor
            var playerGo = new GameObject("Player", typeof(CircleCollider2D), typeof(PlayerInteractor));
            playerGo.transform.SetParent(root.transform);
            var interactor = playerGo.GetComponent<PlayerInteractor>();
            first.Interact(interactor);

            Assert.AreEqual(1, spawner.ActiveStackCount);
            Assert.AreEqual(2, spawner.FreeSlotCount);

            Object.DestroyImmediate(bowl1);
            Object.DestroyImmediate(bowl3);
            Object.DestroyImmediate(cfg);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
