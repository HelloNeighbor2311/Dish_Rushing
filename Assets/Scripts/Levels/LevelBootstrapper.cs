using UnityEngine;

/// <summary>
/// Applies the active <see cref="LevelConfigSO"/> to all gameplay systems before their <c>Start()</c> runs.
/// </summary>
[DefaultExecutionOrder(-100)]
public sealed class LevelBootstrapper : MonoBehaviour
{
    [SerializeField] private CountDownTime countDownTime;
    [SerializeField] private BowlSpawn bowlSpawn;
    [SerializeField] private CustomerSpawner customerSpawner;
    [SerializeField] private OwnerNpc ownerNpc;
    [SerializeField] private ChefNpc chefNpc;
    [SerializeField] private GameOverUI gameOverUI;
    [SerializeField] private RushHourEventDirector rushHourDirector;
    [SerializeField] private RushHourAmbienceController rushAmbienceController;
    [SerializeField] private HudStats hudStats;

    private LevelConfigSO activeLevel;

    private void Awake()
    {
        AudioManager.EnsureExists();

        activeLevel = GameSessionState.CurrentLevel ?? GameSessionState.DefaultLevel;
        if (activeLevel == null) return;

        if (countDownTime == null) countDownTime = FindFirstObjectByType<CountDownTime>();
        if (bowlSpawn == null) bowlSpawn = FindFirstObjectByType<BowlSpawn>();
        if (customerSpawner == null) customerSpawner = FindFirstObjectByType<CustomerSpawner>();
        if (ownerNpc == null) ownerNpc = FindFirstObjectByType<OwnerNpc>();
        if (chefNpc == null) chefNpc = FindFirstObjectByType<ChefNpc>();
        if (gameOverUI == null) gameOverUI = FindFirstObjectByType<GameOverUI>();
        if (rushHourDirector == null) rushHourDirector = FindFirstObjectByType<RushHourEventDirector>();
        if (rushAmbienceController == null) rushAmbienceController = FindFirstObjectByType<RushHourAmbienceController>();
        if (hudStats == null) hudStats = FindFirstObjectByType<HudStats>();

        countDownTime?.Configure(activeLevel);
        bowlSpawn?.Configure(activeLevel);
        customerSpawner?.Configure(activeLevel);
        ownerNpc?.Configure(activeLevel);
        chefNpc?.Configure(activeLevel);
        gameOverUI?.Configure(activeLevel);
        hudStats?.Configure(activeLevel);
        FindFirstObjectByType<Player>()?.Configure(activeLevel);
        if (activeLevel.mode == ShiftMode.Hell)
            gameObject.AddComponent<HellShiftDirector>().Configure(activeLevel);

        if (rushHourDirector != null)
            rushHourDirector.enabled = activeLevel.mode == ShiftMode.RushHour && activeLevel.enableRushWaveEvents;
    }

    private void Start()
    {
        if (activeLevel == null || AudioManager.Instance == null) return;

        AudioManager.Instance.SetActiveMusicVolume(1f);
        if (activeLevel.bgmTrack != null)
            AudioManager.Instance.CrossfadeMusic(activeLevel.bgmTrack, 0.8f);

        if (activeLevel.enableRushAmbience && rushAmbienceController != null)
            rushAmbienceController.StartAmbience(activeLevel);
        else
            AudioManager.Instance.StopAmbience(0f);
    }
}
