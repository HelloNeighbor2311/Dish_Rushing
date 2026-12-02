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

    private void Awake()
    {
        hudRoot = transform.Find("HUD") != null ? transform.Find("HUD").gameObject : null;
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

        if (shiftTimer != null && timerFill != null)
        {
            float ratio = shiftTimer.totalTime > 0f
                ? Mathf.Clamp01(shiftTimer.TimeRemaining / shiftTimer.totalTime) : 0f;
            timerFill.fillAmount = ratio;
            timerFill.color = ratio <= 0.2f ? new Color32(222, 75, 58, 255) :
                ratio <= 0.5f ? new Color32(238, 166, 51, 255) : new Color32(69, 157, 92, 255);
            if (timerText != null)
            {
                int seconds = Mathf.CeilToInt(Mathf.Max(0f, shiftTimer.TimeRemaining));
                timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
        }

        if (interactor != null && carryCountText != null)
            carryCountText.text = $"\u0110ANG MANG: {interactor.CarriedBowls}/{interactor.MaxCarriedBowls}";
    }

    private void RefreshValues()
    {
        if (GameManager.Instance == null) return;
        if (moneyText != null) moneyText.text = $"{GameManager.Instance.Money:N0} \u0111";
        if (needWashingText != null) needWashingText.text = $"B\u00c1T C\u1ea6N R\u1eecA: {GameManager.Instance.BowlsToWash}";
        if (brokenBowlText != null) brokenBowlText.text = $"{GameManager.Instance.BrokenBowls}/{allowedBrokenBowls}";
        if (cleanProgressText != null) cleanProgressText.text = $"B\u00c1T S\u1ea0CH: {GameManager.Instance.CleanBowls}/{requiredCleanBowls}";
    }
}
