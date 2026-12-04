using NUnit.Framework;
using UnityEngine;

public class LevelFlowSessionTests
{
    [Test]
    public void GameSessionState_AdvancesFromRegularToRushHour()
    {
        var l0 = ScriptableObject.CreateInstance<LevelConfigSO>();
        l0.levelId = "regular";
        l0.mode = ShiftMode.Regular;
        l0.skipTutorial = false;

        var l1 = ScriptableObject.CreateInstance<LevelConfigSO>();
        l1.levelId = "rush_hour";
        l1.mode = ShiftMode.RushHour;
        l1.skipTutorial = true;

        var catalog = ScriptableObject.CreateInstance<LevelCatalogSO>();
        catalog.levels = new[] { l0, l1 };

        try
        {
            GameSessionState.SetCatalogForTesting(catalog);
            Assert.AreEqual(0, GameSessionState.CurrentLevelIndex);
            Assert.AreEqual(l0, GameSessionState.CurrentLevel);
            Assert.IsTrue(GameSessionState.HasNextLevel);

            Assert.IsTrue(GameSessionState.AdvanceToNextLevel());
            Assert.AreEqual(1, GameSessionState.CurrentLevelIndex);
            Assert.AreEqual(l1, GameSessionState.CurrentLevel);
            Assert.IsFalse(GameSessionState.HasNextLevel);
            Assert.IsFalse(GameSessionState.AdvanceToNextLevel());
        }
        finally
        {
            GameSessionState.SetCatalogForTesting(null);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(l1);
            Object.DestroyImmediate(l0);
        }
    }

    [Test]
    public void LevelCatalog_ResourceLoadsWhenSetupHasRun()
    {
        var catalog = Resources.Load<LevelCatalogSO>("LevelCatalog");
        Assert.IsNotNull(catalog, "Resources/LevelCatalog.asset should exist. Run Tools/Dish Rushing/Setup Rush Hour & VFX Production if missing.");
        Assert.GreaterOrEqual(catalog.Count, 2);
        Assert.AreEqual(ShiftMode.Regular, catalog.GetLevel(0).mode);
        Assert.AreEqual(ShiftMode.RushHour, catalog.GetLevel(1).mode);
    }
}
