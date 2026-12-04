using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Owns shift time, timer HUD state, and low-time feedback.</summary>
public class CountDownTime : MonoBehaviour
{
    private static Sprite solidFillSprite;

    [Header("Timer Settings")]
    public float totalTime = 120f;
    [SerializeField, Range(0f, 1f)] private float warningThreshold = 0.3f;
    private float timeRemaining;
    private ShiftWarningBorder warning;
    private bool inWarning;
    private float warningStarted;

    [Header("UI")]
    public Image timerFill;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text rushHourBadge;

    [Header("Timer Colors")]
    public Color normalColor = new Color32(54, 201, 165, 255);
    public Color warningColor = new Color32(255, 194, 71, 255);
    public Color dangerColor = new Color32(240, 68, 68, 255);

    private bool isRunning = true;
    private bool held;
    private bool useRushPulse;
    private Vector3 baseTimerScale = Vector3.one;
    public event System.Action Finished;

    public float TimeRemaining => timeRemaining;

    private void Awake()
    {
        ConfigureFillImage(timerFill);
        timeRemaining = totalTime;
        if (timerText != null) baseTimerScale = timerText.rectTransform.localScale;
    }

    public void Configure(LevelConfigSO config)
    {
        if (config == null) return;
        totalTime = Mathf.Max(1f, config.durationSeconds);
        timeRemaining = totalTime;
        isRunning = true;
        ClearWarning();
        useRushPulse = config.useRushTimerSkin;

        if (useRushPulse)
        {
            normalColor = new Color32(255, 138, 0, 255);
            warningColor = new Color32(255, 61, 0, 255);
            dangerColor = new Color32(213, 0, 0, 255);
        }

        if (rushHourBadge != null)
        {
            bool showBadge = useRushPulse && !string.IsNullOrEmpty(config.timerBadgeText);
            rushHourBadge.text = showBadge ? config.timerBadgeText : string.Empty;
            Transform parent = rushHourBadge.transform.parent;
            if (parent != null && parent.name == "RushHourBadge") parent.gameObject.SetActive(showBadge);
            else rushHourBadge.gameObject.SetActive(showBadge);
        }
        UpdateTimerUI();
    }

    /// <summary>Keeps the clock at full time until Release.</summary>
    public void Hold() => held = true;
    public void Release() => held = false;

    public void AddTime(float seconds)
    {
        if (!isRunning || seconds <= 0f || timeRemaining <= 0f) return;
        timeRemaining = Mathf.Min(totalTime, timeRemaining + seconds);
        if (timeRemaining > totalTime * warningThreshold) ClearWarning();
        UpdateTimerUI();
    }

    private void LateUpdate()
    {
        if (timeRemaining <= 0f || timeRemaining > totalTime * warningThreshold ||
            (GameManager.Instance != null && GameManager.Instance.ShiftEnded))
        {
            ClearWarning();
            return;
        }
        if (held || Time.timeScale <= 0f)
        {
            if (warning != null) warning.gameObject.SetActive(false);
            return;
        }
        if (!inWarning)
        {
            if (warning == null) warning = ShiftWarningBorder.Create(transform);
            warningStarted = Time.time;
            inWarning = warning != null;
        }
        if (warning != null)
        {
            warning.gameObject.SetActive(true);
            warning.Display(Time.time - warningStarted, timeRemaining, timerFill);
        }
    }

    private void ClearWarning()
    {
        if (warning != null) warning.gameObject.SetActive(false);
        inWarning = false;
    }

    private void OnDisable() => ClearWarning();

    internal static void ConfigureFillImage(Image image)
    {
        if (image == null) return;
        if (image.sprite == null)
        {
            if (solidFillSprite == null)
            {
                Texture2D white = Texture2D.whiteTexture;
                solidFillSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                    new Vector2(0.5f, 0.5f), 100f);
                solidFillSprite.name = "Runtime HUD Fill Sprite";
                solidFillSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            image.sprite = solidFillSprite;
        }
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.raycastTarget = false;
    }

    private void Update()
    {
        if (!isRunning || held || Time.timeScale <= 0f) return;
        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
        UpdateTimerUI();
        if (timeRemaining <= 0f)
        {
            isRunning = false;
            ClearWarning();
            GameOver();
        }
    }

    private void UpdateTimerUI()
    {
        float progress = totalTime > 0f ? Mathf.Clamp01(timeRemaining / totalTime) : 0f;
        if (timerFill != null)
        {
            timerFill.fillAmount = progress;
            timerFill.color = progress > 0.5f ? normalColor :
                progress > 0.2f ? warningColor : dangerColor;
        }
        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, timeRemaining));
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            float pulse = useRushPulse && progress <= 0.2f && timeRemaining > 0f
                ? 1f + 0.06f * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 4f)) : 1f;
            timerText.rectTransform.localScale = baseTimerScale * pulse;
        }
    }

    private void GameOver()
    {
        if (timerText != null) timerText.text = "00:00";
        Finished?.Invoke();
        Debug.Log("HẾT THỜI GIAN!");
    }
}
