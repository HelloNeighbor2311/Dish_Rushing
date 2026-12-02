using UnityEngine;

/// <summary>Cross-scene active level session and PlayerPrefs persistence for Rush-hour unlock & high score.</summary>
public static class GameSessionState
{
    public const string RushHourUnlockedKey = "DishRushing.RushHourUnlocked";
    public const string RushHourBestMoneyKey = "DishRushing.RushHourBestMoney";
    public const string RushHourBestStarsKey = "DishRushing.RushHourBestStars";

    public const string HellUnlockedKey = "DishRushing.HellUnlocked";
    public const string HellCompletedKey = "DishRushing.HellCompleted";
    public static bool IsHellUnlocked => PlayerPrefs.GetInt(HellUnlockedKey, 0) == 1 || PlayerPrefs.GetInt(RushHourBestStarsKey, 0) >= 1;
    public static void UnlockHell() { PlayerPrefs.SetInt(HellUnlockedKey, 1); PlayerPrefs.Save(); }
    public static void CompleteHell() { PlayerPrefs.SetInt(HellCompletedKey, 1); PlayerPrefs.Save(); }

    private static LevelCatalogSO cachedCatalog;
    private static int currentLevelIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        cachedCatalog = null;
        currentLevelIndex = 0;
    }

    public static LevelCatalogSO ActiveCatalog
    {
        get
        {
            if (cachedCatalog == null)
                cachedCatalog = Resources.Load<LevelCatalogSO>("LevelCatalog");
            return cachedCatalog;
        }
    }

    public static int CurrentLevelIndex => currentLevelIndex;

    public static LevelConfigSO DefaultLevel => ActiveCatalog != null ? ActiveCatalog.GetLevel(0) : null;

    public static LevelConfigSO CurrentLevel => ActiveCatalog != null ? ActiveCatalog.GetLevel(currentLevelIndex) : null;

    public static bool HasNextLevel => ActiveCatalog != null && currentLevelIndex + 1 < ActiveCatalog.Count;

    public static void SetCatalogForTesting(LevelCatalogSO catalog)
    {
        cachedCatalog = catalog;
        currentLevelIndex = 0;
    }

    public static void SelectLevel(int index)
    {
        if (ActiveCatalog == null || ActiveCatalog.Count == 0)
        {
            currentLevelIndex = 0;
            return;
        }
        currentLevelIndex = Mathf.Clamp(index, 0, ActiveCatalog.Count - 1);
    }

    public static bool AdvanceToNextLevel()
    {
        if (!HasNextLevel) return false;
        currentLevelIndex++;
        return true;
    }

    public static bool IsRushHourUnlocked => PlayerPrefs.GetInt(RushHourUnlockedKey, 0) == 1;

    public static void UnlockRushHour()
    {
        PlayerPrefs.SetInt(RushHourUnlockedKey, 1);
        PlayerPrefs.Save();
    }

    public static int CalculateRushHourStars(int money, LevelConfigSO level)
    {
        if (level == null || money < level.targetWinMoney) return 0;
        if (money >= level.threeStarMoney) return 3;
        if (money >= level.twoStarMoney) return 2;
        return 1;
    }

    public static bool RecordRushHourWin(int money, int stars, out int bestMoney, out int bestStars)
    {
        int prevBest = PlayerPrefs.GetInt(RushHourBestMoneyKey, 0);
        int prevStars = PlayerPrefs.GetInt(RushHourBestStarsKey, 0);
        bool isNewRecord = money > prevBest;
        bestMoney = Mathf.Max(prevBest, money);
        bestStars = Mathf.Max(prevStars, stars);
        if (isNewRecord || stars > prevStars)
        {
            PlayerPrefs.SetInt(RushHourBestMoneyKey, bestMoney);
            PlayerPrefs.SetInt(RushHourBestStarsKey, bestStars);
            PlayerPrefs.Save();
        }
        return isNewRecord;
    }
}
