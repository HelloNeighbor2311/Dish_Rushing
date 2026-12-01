using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Keeps the money and "bowls to wash" HUD texts in sync with GameManager.</summary>
public class HudStats : MonoBehaviour
{
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text needWashingText;
    [SerializeField] private TMP_Text brokenBowlText;
    [SerializeField] private Image staminaFill;
    [SerializeField] private TMP_Text staminaText;
    private Player player;
    private PlayerInteractor interactor;
    private GameOverUI rules;
    private float lossMessageUntil;
    private string lossMessage;

    private void Start()
    {
        player = FindFirstObjectByType<Player>();
        rules = FindFirstObjectByType<GameOverUI>();
        needWashingText.enableAutoSizing = true;
        needWashingText.fontSizeMin = 13;
        needWashingText.fontSizeMax = needWashingText.fontSize;
        if (brokenBowlText != null)
        {
            brokenBowlText.enableAutoSizing = true;
            brokenBowlText.fontSizeMin = 14;
            brokenBowlText.fontSizeMax = brokenBowlText.fontSize;
        }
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
        GameManager.Instance.BowlBrokenEvent += OnBroken;
        GameManager.Instance.BowlWashedEvent += OnWashed;
        Refresh();
    }

    private void Update()
    {
        if (lossMessage != null && Time.unscaledTime >= lossMessageUntil)
        {
            lossMessage = null;
            Refresh();
        }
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
            string load = interactor != null && interactor.CleanBowls > 0
                ? $"{bowls} sạch → kệ"
                : $"{bowls}/{capacity}";
            staminaText.text = $"{Mathf.CeilToInt(ratio * 100f)}% | {load}";
            if (player.IsStaminaLow) staminaText.text += " | REST";
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.Changed -= Refresh;
        GameManager.Instance.BowlBrokenEvent -= OnBroken;
        GameManager.Instance.BowlWashedEvent -= OnWashed;
    }

    private void OnBroken(int count) => ShowLoss($"Rơi vỡ {count} bát");
    private void OnWashed(bool clean)
    {
        if (!clean) ShowLoss("Nộp bát quá bẩn");
    }

    private void ShowLoss(string message)
    {
        lossMessage = message;
        lossMessageUntil = Time.unscaledTime + 2f;
        Refresh();
    }

    private void Refresh()
    {
        moneyText.text = GameManager.Instance.Money.ToString();
        var game = GameManager.Instance;
        needWashingText.text = $"Cần rửa: {game.BowlsToWash} · Chờ giao: {game.WaitingForDelivery}\nĐã giao: {game.Delivered}/{rules?.DeliveryTarget}";
        if (brokenBowlText != null) brokenBowlText.text = $"Hỏng + vỡ: {game.Losses}/{rules?.LossLimit}" +
            (lossMessage != null ? "\n" + lossMessage : "");
    }
}
