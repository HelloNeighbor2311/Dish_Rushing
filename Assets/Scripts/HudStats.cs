using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Updates the editable gameplay HUD and level-specific shift details.</summary>
public sealed class HudStats : MonoBehaviour
{
    [Header("Shift targets")]
    [SerializeField, Min(1)] private int requiredCleanBowls = 10;
    [SerializeField, Min(0)] private int allowedBrokenBowls = 3;

    [Header("HUD text")]
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text needWashingText;
    [SerializeField] private TMP_Text brokenBowlText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text staminaText;
    [SerializeField] private TMP_Text cleanProgressText;
    [SerializeField] private TMP_Text carryCountText;
    [SerializeField] private TMP_Text deliveryText;
    [SerializeField] private TMP_Text rushBonusBanner;

    [Header("HUD bars")]
    [SerializeField] private Image timerFill;
    [SerializeField] private Image staminaFill;

    [Header("Gameplay references")]
    [SerializeField] private CountDownTime shiftTimer;

    private Player player;
    private PlayerInteractor interactor;
    private GameObject hudRoot;
    private LevelConfigSO levelConfig;

    public void Configure(LevelConfigSO config)
    {
        levelConfig = config;
        if (GameManager.Instance != null) RefreshValues();
    }

    private void Awake()
    {
        Transform hud = transform.Find("HUD");
        hudRoot = hud != null ? hud.gameObject : null;
        CountDownTime.ConfigureFillImage(timerFill);
        CountDownTime.ConfigureFillImage(staminaFill);
        if (shiftTimer == null) shiftTimer = FindFirstObjectByType<CountDownTime>();
        player = FindFirstObjectByType<Player>();
        interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
    }

    private void OnEnable() => BindGameManager();

    private void Start()
    {
        BindGameManager();
        RefreshValues();
        Update();
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.Changed -= RefreshValues;
    }

    private void BindGameManager()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.Changed -= RefreshValues;
        GameManager.Instance.Changed += RefreshValues;
    }

    private void Update()
    {
        if (hudRoot != null) hudRoot.SetActive(Time.timeScale > 0f);

        if (player != null && staminaFill != null)
        {
            float ratio = Mathf.Clamp01(player.StaminaRatio);
            staminaFill.fillAmount = ratio;
            staminaFill.color = ratio <= 0.2f ? new Color32(222, 75, 58, 255) :
                ratio <= 0.4f ? new Color32(238, 166, 51, 255) : new Color32(69, 157, 92, 255);
            if (staminaText != null) staminaText.text = $"THỂ LỰC   {Mathf.CeilToInt(ratio * 100f)}%";
        }

        if (shiftTimer != null)
        {
            float ratio = shiftTimer.totalTime > 0f
                ? Mathf.Clamp01(shiftTimer.TimeRemaining / shiftTimer.totalTime) : 0f;
            if (timerFill != null)
            {
                timerFill.fillAmount = ratio;
                timerFill.color = ratio <= 0.2f ? new Color32(222, 75, 58, 255) :
                    ratio <= 0.5f ? new Color32(238, 166, 51, 255) : new Color32(69, 157, 92, 255);
            }
            if (timerText != null)
            {
                int seconds = Mathf.CeilToInt(Mathf.Max(0f, shiftTimer.TimeRemaining));
                timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
        }

        if (interactor != null && carryCountText != null)
            carryCountText.text = $"ĐANG MANG: {interactor.CarriedBowls}/{interactor.MaxCarriedBowls}";
    }

    private void RefreshValues()
    {
        var manager = GameManager.Instance;
        if (manager == null) return;
        LevelConfigSO activeLevel = levelConfig != null ? levelConfig : GameSessionState.CurrentLevel;
        bool isRushHour = activeLevel != null && activeLevel.mode == ShiftMode.RushHour;
        if (moneyText != null)
            moneyText.text = isRushHour ? $"{manager.Money}/{activeLevel.targetWinMoney} xu" : $"{manager.Money:N0} đ";
        if (needWashingText != null) needWashingText.text = $"BÁT CẦN RỬA: {manager.BowlsToWash}";
        if (brokenBowlText != null)
            brokenBowlText.text = activeLevel != null && activeLevel.mode == ShiftMode.Hell
                ? $"Vỡ: {manager.BrokenBowls}/{activeLevel.allowedMistakes}"
                : $"{manager.TotalMistakes}/{allowedBrokenBowls}";
        if (cleanProgressText != null)
            cleanProgressText.text = $"BÁT SẠCH: {manager.DeliveredBowls}/{requiredCleanBowls}";
        if (deliveryText != null)
            deliveryText.text = $"Chờ giao: {manager.PendingDelivery} | Đã giao: {manager.DeliveredBowls}";
        if (activeLevel != null && activeLevel.mode == ShiftMode.Hell && deliveryText != null)
            deliveryText.text = $"Đã giao: {manager.DeliveredBowls}/{activeLevel.requiredCleanBowls} | Chờ giao: {manager.PendingDelivery}";
        if (rushBonusBanner != null)
        {
            bool showBonus = isRushHour && manager.BonusPerBowl > 0;
            rushBonusBanner.gameObject.SetActive(showBonus);
            if (showBonus) rushBonusBanner.text = $"GIỜ VÀNG: +{manager.BonusPerBowl} XU/BÁT!";
        }
    }
}
