using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Updates the editable HUD objects authored in the GamePlay scene.</summary>
// HUD elements are authored in the scene hierarchy and stay designer-adjustable.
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

    [Header("HUD bars")]
    [SerializeField] private Image timerFill;
    [SerializeField] private Image staminaFill;

    [Header("Gameplay references")]
    [SerializeField] private CountDownTime shiftTimer;

    private Player player;
    private PlayerInteractor interactor;
    private GameObject hudRoot;
    [SerializeField] private TMP_Text rushBonusBanner;
    private TMP_Text cleanCaption, payCaption, timerCaption, brokenCaption;
    private LevelConfigSO level;

    public void Configure(LevelConfigSO config)
    {
        level = config;
        RefreshValues();
    }

    private void Awake()
    {
        hudRoot = transform.Find("HUD") != null ? transform.Find("HUD").gameObject : null;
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

    private void OnEnable()
    {
        BindGameManager();
    }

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
            if (staminaText != null) staminaText.text = $"TH\u1ec2 L\u1ef0C   {Mathf.CeilToInt(ratio * 100f)}%";
        }

        if (interactor != null && carryCountText != null)
            carryCountText.text = $"\u0110ANG MANG: {interactor.CarriedBowls}/{interactor.MaxCarriedBowls}";
    }

    private void RefreshValues()
    {
        var game = GameManager.Instance;
        if (game == null) return;
        var config = level != null ? level : GameSessionState.CurrentLevel;
        bool rush = config != null && config.mode == ShiftMode.RushHour;
        bool hell = config != null && config.mode == ShiftMode.Hell;
        int quota = config != null ? config.requiredCleanBowls : requiredCleanBowls;
        int limit = config != null ? config.allowedMistakes : allowedBrokenBowls;
        if (moneyText != null) moneyText.text = rush ? $"{game.Money}/{config.targetWinMoney} xu" : $"{game.Money:N0} đ";
        if (needWashingText != null) needWashingText.text = $"BÁT CẦN RỬA: {game.BowlsToWash}";
        if (brokenCaption != null) brokenCaption.text = hell ? "ĐÃ VỠ" : $"LỖI ({game.RejectedBowls} hỏng, {game.BrokenBowls} vỡ)";
        if (brokenBowlText != null) brokenBowlText.text = $"{(hell ? game.BrokenBowls : game.TotalMistakes)}/{limit}";
        if (cleanProgressText != null) cleanProgressText.text = rush ? $"ĐÃ GIAO: {game.DeliveredBowls}" : $"ĐÃ GIAO: {game.DeliveredBowls}/{quota}";
        if (cleanCaption != null) cleanCaption.text = $"Sạch {game.CleanBowls} · Chờ {game.PendingDelivery} · Bẩn {game.BowlsToWash}";
        bool bonus = rush && game.BonusPerBowl > 0;
        if (rushBonusBanner != null) rushBonusBanner.gameObject.SetActive(bonus);
        if (payCaption != null) payCaption.text = bonus ? $"GIỜ VÀNG +{game.BonusPerBowl} XU/BÁT" : "TIỀN CÔNG";
        if (timerCaption != null) timerCaption.text = config != null && config.useRushTimerSkin ? config.timerBadgeText : "THỜI GIAN";
    }
}
