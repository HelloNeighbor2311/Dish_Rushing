using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Keeps the money and "bowls to wash" HUD texts in sync with GameManager.</summary>
public class HudStats : MonoBehaviour
{
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text needWashingText;
    [SerializeField] private TMP_Text brokenBowlText;
    [SerializeField] private TMP_Text deliveryText;
    [SerializeField] private Image staminaFill;
    [SerializeField] private TMP_Text staminaText;
    [SerializeField] private TMP_Text rushBonusBanner;
    private Player player;
    private PlayerInteractor interactor;
    private LevelConfigSO levelConfig;

    public void Configure(LevelConfigSO config)
    {
        levelConfig = config;
        if (GameManager.Instance != null) Refresh();
    }

    private void Start()
    {
        player = FindFirstObjectByType<Player>();
        if (player != null) interactor = player.GetComponent<PlayerInteractor>();
        if (staminaText == null && staminaFill != null && moneyText != null)
        {
            var label = new GameObject("StaminaAndCarryCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(staminaFill.transform.parent, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            staminaText = label.GetComponent<TextMeshProUGUI>();
            staminaText.font = moneyText.font;
            staminaText.fontSize = 14;
            staminaText.color = Color.black;
            staminaText.alignment = TextAlignmentOptions.Center;
            staminaText.raycastTarget = false;
        }
        GameManager.Instance.Changed += Refresh;
        Refresh();
    }

    private void Update()
    {
        if (player == null) return;
        float ratio = player.StaminaRatio;
        if (staminaFill != null)
        {
            staminaFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
            staminaFill.color = ratio <= 0.2f ? new Color32(240, 68, 68, 255) :
                ratio <= 0.4f ? new Color32(255, 194, 71, 255) : new Color32(54, 201, 165, 255);
        }
        if (staminaText != null)
        {
            int bowls = interactor != null ? interactor.CarriedBowls : 0;
            int capacity = interactor != null ? interactor.MaxCarriedBowls : 0;
            staminaText.text = $"{Mathf.CeilToInt(ratio * 100f)}% | {bowls}/{capacity}";
            if (player.IsStaminaLow) staminaText.text += " | REST";
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.Changed -= Refresh;
    }

    private void Refresh()
    {
        var manager = GameManager.Instance;
        LevelConfigSO activeLevel = levelConfig != null ? levelConfig : GameSessionState.CurrentLevel;
        bool isRushHour = activeLevel != null && activeLevel.mode == ShiftMode.RushHour;
        moneyText.text = isRushHour ? $"{manager.Money}/{activeLevel.targetWinMoney} xu" : manager.Money.ToString();
        needWashingText.text = $"Cần rửa: {manager.BowlsToWash}";
        if (deliveryText != null) deliveryText.text = $"Chờ giao: {manager.PendingDelivery}  |  Đã giao: {manager.DeliveredBowls}";
        if (brokenBowlText != null) brokenBowlText.text = $"Lỗi: {manager.TotalMistakes} (hỏng {manager.RejectedBowls}, vỡ {manager.BrokenBowls})";
        if (activeLevel != null && activeLevel.mode == ShiftMode.Hell)
        {
            if (deliveryText != null) deliveryText.text = $"Đã giao: {manager.DeliveredBowls}/{activeLevel.requiredCleanBowls} | Chờ giao: {manager.PendingDelivery}";
            if (brokenBowlText != null) brokenBowlText.text = $"Vỡ: {manager.BrokenBowls}/{activeLevel.allowedMistakes}";
        }
        if (rushBonusBanner != null)
        {
            bool showBonus = isRushHour && manager.BonusPerBowl > 0;
            rushBonusBanner.gameObject.SetActive(showBonus);
            if (showBonus) rushBonusBanner.text = $"GIỜ VÀNG: +{manager.BonusPerBowl} XU/BÁT!";
        }
    }
}
