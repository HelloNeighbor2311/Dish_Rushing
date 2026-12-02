using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

public class HellShiftTests
{
    [TestCase(17, 0, 1f, HellShiftRules.Result.InProgress)]
    [TestCase(18, 0, 1f, HellShiftRules.Result.Won)]
    [TestCase(18, 1, 1f, HellShiftRules.Result.Won)]
    [TestCase(18, 2, 1f, HellShiftRules.Result.TooManyBroken)]
    [TestCase(0, 2, 100f, HellShiftRules.Result.TooManyBroken)]
    [TestCase(17, 0, 0f, HellShiftRules.Result.TimeExpired)]
    [TestCase(18, 0, 0f, HellShiftRules.Result.TimeExpired)]
    public void HellRulesRespectQuotaBrokenLimitAndDeadline(int delivered, int broken, float remaining, HellShiftRules.Result result)
    {
        Assert.AreEqual(result, HellShiftRules.Evaluate(delivered, 18, broken, 1, remaining));
    }

    [Test]
    public void HellCatalogAndAudioAreWiredWithoutChangingRushHour()
    {
        var catalog = Resources.Load<LevelCatalogSO>("LevelCatalog");
        Assert.AreEqual(3, catalog.Count);
        Assert.AreEqual(ShiftMode.RushHour, catalog.GetLevel(1).mode);
        Assert.AreEqual(80, catalog.GetLevel(1).targetWinMoney);
        var hell = catalog.GetLevel(2);
        Assert.AreEqual(ShiftMode.Hell, hell.mode);
        Assert.AreEqual(150f, hell.durationSeconds);
        Assert.AreEqual(18, hell.requiredCleanBowls);
        Assert.AreEqual(1, hell.allowedMistakes);
        Assert.IsFalse(hell.chefHelpEnabled);
        Assert.IsFalse(hell.infiniteSpawn);
        Assert.IsFalse(hell.enableRushWaveEvents);
        Assert.AreEqual(1.2f, hell.carryingStaminaMultiplier);
        Assert.IsNotNull(hell.bgmTrack.clip);
        Assert.IsNotNull(hell.ambientBedClip);
        Assert.IsNotNull(hell.hellWarningClip);
        Assert.AreNotEqual(catalog.GetLevel(1).bgmTrack.clip, hell.bgmTrack.clip);
    }

    [Test]
    public void ExactBowlBudgetWaitsForFreeSlotsWithoutOvershooting()
    {
        var root = new GameObject("HellSpawnTest");
        var spawn = root.AddComponent<BowlSpawn>();
        var template = new GameObject("DishTemplate", typeof(SpriteRenderer), typeof(DishPickup));
        var bowl = ScriptableObject.CreateInstance<BowlSO>();
        bowl.bowlCount = 3;
        try
        {
            spawn.dishese = template;
            spawn.bowlSOs = new List<BowlSO> { bowl };
            spawn.spawnPositions = new List<Transform>();
            for (int i = 0; i < 2; i++)
            {
                var slot = new GameObject("Slot").transform;
                slot.SetParent(root.transform);
                spawn.spawnPositions.Add(slot);
            }
            Assert.AreEqual(6, spawn.SpawnExactBowls(7));
            Assert.AreEqual(0, spawn.SpawnExactBowls(1));
            Object.DestroyImmediate(spawn.spawnPositions[0].GetChild(0).gameObject);
            Assert.AreEqual(1, spawn.SpawnExactBowls(1));
            Assert.AreEqual(1, spawn.spawnPositions[0].GetComponentInChildren<DishPickup>().BowlCount);
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(template);
            Object.DestroyImmediate(bowl);
        }
    }
}
