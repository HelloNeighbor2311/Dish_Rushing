using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class RushHourWinConditionTests
{
    [Test]
    public void RushHour_StarsAndHighScore_AndBonusPerBowlBehaviour()
    {
        var level = ScriptableObject.CreateInstance<LevelConfigSO>();
        var gmGo = new GameObject("GM", typeof(GameManager));
        try
        {
            level.mode = ShiftMode.RushHour;
            level.targetWinMoney = 80;
            level.twoStarMoney = 130;
            level.threeStarMoney = 180;

            Assert.AreEqual(0, GameSessionState.CalculateRushHourStars(79, level));
            Assert.AreEqual(1, GameSessionState.CalculateRushHourStars(80, level));
            Assert.AreEqual(2, GameSessionState.CalculateRushHourStars(130, level));
            Assert.AreEqual(3, GameSessionState.CalculateRushHourStars(180, level));

            var gm = gmGo.GetComponent<GameManager>();
            int changedCount = 0;
            gm.Changed += () => changedCount++;

            gm.SetBonusPerBowl(2);
            Assert.AreEqual(2, gm.BonusPerBowl);
            Assert.AreEqual(1, changedCount);

            // Same value should not re-emit Changed
            gm.SetBonusPerBowl(2);
            Assert.AreEqual(1, changedCount);

            gm.BowlWashed(true); // PendingDelivery = 1
            Assert.IsTrue(gm.Deliver(new[] { BowlQuality.Standard })); // 5 + 2 = 7
            Assert.AreEqual(7, gm.Money);

            gm.ResetShiftScore();
            Assert.AreEqual(0, gm.BonusPerBowl);
            Assert.AreEqual(0, gm.Money);
        }
        finally
        {
            Object.DestroyImmediate(gmGo);
            Object.DestroyImmediate(level);
        }
    }

    [Test]
    public void RushHour_EvaluateTimeExpired_QuotaNotMetVsWin()
    {
        var gmGo = new GameObject("GM", typeof(GameManager));
        var goUiObj = new GameObject("GameOverUIHost", typeof(GameOverUI));
        var level = ScriptableObject.CreateInstance<LevelConfigSO>();
        try
        {
            level.mode = ShiftMode.RushHour;
            level.shiftEndsOnQuota = false;
            level.requiredCleanBowls = 0;
            level.targetWinMoney = 80;
            level.allowedMistakes = 5;

            var gm = gmGo.GetComponent<GameManager>();
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gm, null);
            var ui = goUiObj.GetComponent<GameOverUI>();
            ui.Configure(level);

            // Delivering 10 bowls in RushHour must NOT end shift early (shiftEndsOnQuota == false)
            for (int i = 0; i < 10; i++)
            {
                gm.BowlWashed(true);
                gm.Deliver(new[] { BowlQuality.Standard }); // 50 xu total (< 80)
            }
            var onShiftProgress = typeof(GameOverUI).GetMethod("OnShiftProgress", BindingFlags.Instance | BindingFlags.NonPublic);
            onShiftProgress.Invoke(ui, null);
            Assert.IsFalse(gm.ShiftEnded);

            // At timeout with 50 xu (< 80) -> loses with ShiftEnded = true
            var eval = typeof(GameOverUI).GetMethod("EvaluateTimeExpired", BindingFlags.Instance | BindingFlags.NonPublic);
            eval.Invoke(ui, null);
            Assert.IsTrue(gm.ShiftEnded);
        }
        finally
        {
            Time.timeScale = 1f;
            var view = Object.FindFirstObjectByType<GameOverView>();
            if (view != null) Object.DestroyImmediate(view.gameObject);
            Object.DestroyImmediate(goUiObj);
            typeof(GameManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gmGo.GetComponent<GameManager>(), null);
            Object.DestroyImmediate(gmGo);
            Object.DestroyImmediate(level);
        }
    }
}
