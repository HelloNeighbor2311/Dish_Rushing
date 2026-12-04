using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CountDownTime : MonoBehaviour
{
    [Header("Timer Settings")]
    public float totalTime = 120f;
    private float timeRemaining;

    [Header("UI")]
    public Image timerFill;
    public TMP_Text timerText;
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

    public void Configure(LevelConfigSO config)
    {
        if (config == null) return;
        totalTime = Mathf.Max(1f, config.durationSeconds);
        timeRemaining = totalTime;
        useRushPulse = config.useRushTimerSkin;

        if (config.useRushTimerSkin)
        {
            normalColor = new Color32(255, 138, 0, 255);
            warningColor = new Color32(255, 61, 0, 255);
            dangerColor = new Color32(213, 0, 0, 255);
        }

        if (rushHourBadge != null)
        {
            bool showBadge = config.useRushTimerSkin && !string.IsNullOrEmpty(config.timerBadgeText);
            rushHourBadge.text = showBadge ? config.timerBadgeText : string.Empty;
            if (rushHourBadge.transform.parent != null && rushHourBadge.transform.parent.name == "RushHourBadge")
                rushHourBadge.transform.parent.gameObject.SetActive(showBadge);
            else
                rushHourBadge.gameObject.SetActive(showBadge);
        }

        UpdateTimerUI();
    }

    /// <summary>Keeps the clock at full time until Release. Call before Start (e.g. from another Awake).</summary>
    public void Hold() { held = true; }

    public void Release() { held = false; }

    void Awake()
    {
        ConfigureFillImage(timerFill);
        timeRemaining = totalTime;
        if (timerText != null) baseTimerScale = timerText.rectTransform.localScale;
    }

    private static Sprite solidFillSprite;

    internal static void ConfigureFillImage(Image image)
    {
        if (image == null) return;
        if (image.sprite == null)
        {
            if (solidFillSprite == null)
            {
                var white = Texture2D.whiteTexture;
                solidFillSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), Vector2.one * 0.5f);
                solidFillSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            image.sprite = solidFillSprite;
        }
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.raycastTarget = false;
    }

    void Start()
    {
        UpdateTimerUI();
    }

    void Update()
    {
        if (!isRunning || held)
            return;

        if (timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;

            timeRemaining = Mathf.Max(0, timeRemaining);

            UpdateTimerUI();
        }
        if (timeRemaining <= 0f)
        {
            isRunning = false;
            GameOver();
        }
    }

    void UpdateTimerUI()
    {
        if (timerFill == null || timerText == null)
        {
            Debug.LogError("Bạn chưa gán TimerFill hoặc TimerText!");
            return;
        }

        float progress = timeRemaining / totalTime;


        // Cập nhật chiều dài thanh thời gian
        timerFill.fillAmount = progress;

        // Thay đổi màu theo thời gian còn lại
        if (progress > 0.5f)
        {
            timerFill.color = normalColor;
            timerText.rectTransform.localScale = baseTimerScale;
        }
        else if (progress > 0.2f)
        {
            timerFill.color = warningColor;
            timerText.rectTransform.localScale = baseTimerScale;
        }
        else
        {
            timerFill.color = dangerColor;
            if (useRushPulse && timeRemaining > 0f)
            {
                float pulse = 1f + 0.06f * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 4f));
                timerText.rectTransform.localScale = baseTimerScale * pulse;
            }
            else
            {
                timerText.rectTransform.localScale = baseTimerScale;
            }
        }

        // Hiển thị phút và giây
        int minutes = Mathf.FloorToInt(timeRemaining / 60);
        int seconds = Mathf.FloorToInt(timeRemaining % 60);

        timerText.text = string.Format("{0:00}:{1:00}",
            minutes, seconds);
    }

    void GameOver()
    {
        timerText.text = "00:00";
        Finished?.Invoke();
        Debug.Log("HẾT THỜI GIAN!");
    }
}
