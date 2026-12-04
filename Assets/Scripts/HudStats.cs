using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Updates both authored HUD layouts and mode-specific shift counters.</summary>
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
    private TMP_Text cleanCaption;
    private TMP_Text payCaption;
    private TMP_Text timerCaption;
    private TMP_Text brokenCaption;

    public void Configure(LevelConfigSO config)
    {
        if (config != null) levelConfig = config;
        RefreshValues();
    }

    private void Awake()
    {
        Transform hud = transform.Find("HUD");
        hudRoot = hud != null ? hud.gameObject : null;
        cleanCaption = transform.Find("HUD/CleanProgress/CleanCaption")?.GetComponent<TMP_Text>();
        payCaption = transform.Find("HUD/CurrentPay/PayCaption")?.GetComponent<TMP_Text>();
        timerCaption = transform.Find("HUD/ShiftStatus/TimerLabel")?.GetComponent<TMP_Text>();
        brokenCaption = transform.Find("HUD/ShiftStatus/BrokenLabel")?.GetComponent<TMP_Text>();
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

        if (player != null)
        {
            float ratio = Mathf.Clamp01(player.StaminaRatio);
            if (staminaFill != null)
            {
                staminaFill.fillAmount = ratio;
                staminaFill.color = ratio <= 0.2f ? new Color32(222, 75, 58, 255) :
                    ratio <= 0.4f ? new Color32(238, 166, 51, 255) : new Color32(69, 157, 92, 255);
            }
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
        GameManager game = GameManager.Instance;
        if (game == null) return;
        LevelConfigSO level = levelConfig != null ? levelConfig : GameSessionState.CurrentLevel;
        bool rush = level != null && level.mode == ShiftMode.RushHour;
        bool hell = level != null && level.mode == ShiftMode.Hell;
        int quota = level != null ? level.requiredCleanBowls : requiredCleanBowls;
        int mistakeLimit = level != null ? level.allowedMistakes : allowedBrokenBowls;

        if (moneyText != null)
            moneyText.text = rush ? $"{game.Money}/{level.targetWinMoney} xu" : $"{game.Money:N0} đ";
        if (needWashingText != null) needWashingText.text = $"BÁT CẦN RỬA: {game.BowlsToWash}";
        if (brokenBowlText != null)
            brokenBowlText.text = $"{(hell ? game.BrokenBowls : game.TotalMistakes)}/{mistakeLimit}";
        if (brokenCaption != null)
            brokenCaption.text = hell ? "ĐÃ VỠ" : $"LỖI ({game.RejectedBowls} hỏng, {game.BrokenBowls} vỡ)";
        if (cleanProgressText != null)
            cleanProgressText.text = rush ? $"ĐÃ GIAO: {game.DeliveredBowls}" : $"ĐÃ GIAO: {game.DeliveredBowls}/{quota}";
        if (deliveryText != null)
            deliveryText.text = $"Chờ giao: {game.PendingDelivery} | Đã giao: {game.DeliveredBowls}";
        if (hell && deliveryText != null)
            deliveryText.text = $"Đã giao: {game.DeliveredBowls}/{quota} | Chờ giao: {game.PendingDelivery}";
        if (cleanCaption != null)
            cleanCaption.text = $"Sạch {game.CleanBowls} · Chờ {game.PendingDelivery} · Bẩn {game.BowlsToWash}";

        bool bonusActive = rush && game.BonusPerBowl > 0;
        if (rushBonusBanner != null)
        {
            rushBonusBanner.gameObject.SetActive(bonusActive);
            if (bonusActive) rushBonusBanner.text = $"GIỜ VÀNG +{game.BonusPerBowl} XU/BÁT";
        }
        if (payCaption != null)
            payCaption.text = bonusActive ? $"GIỜ VÀNG +{game.BonusPerBowl} XU/BÁT" : "TIỀN CÔNG";
        if (timerCaption != null)
            timerCaption.text = level != null && level.useRushTimerSkin && !string.IsNullOrEmpty(level.timerBadgeText)
                ? level.timerBadgeText : "THỜI GIAN";
    }
}
