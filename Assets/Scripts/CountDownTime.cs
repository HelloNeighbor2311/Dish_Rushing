using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CountDownTime : MonoBehaviour
{
    private static Sprite solidFillSprite;
    [Header("Timer Settings")]
    public float totalTime = 120f;
    private float timeRemaining;

    [Header("UI")]
    public Image timerFill;
    public TMP_Text timerText;

    [Header("Timer Colors")]
    public Color normalColor = new Color32(54, 201, 165, 255);
    public Color warningColor = new Color32(255, 194, 71, 255);
    public Color dangerColor = new Color32(240, 68, 68, 255);

    private bool isRunning = true;
    private bool held;
    public event System.Action Finished;

    public float TimeRemaining => timeRemaining;

    private void Awake()
    {
        ConfigureFillImage(timerFill);
    }

    internal static void ConfigureFillImage(Image image)
    {
        if (image == null) return;
        if (solidFillSprite == null)
        {
            solidFillSprite = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                new Vector2(0.5f, 0.5f), 100f);
            solidFillSprite.name = "Runtime HUD Fill Sprite";
            solidFillSprite.hideFlags = HideFlags.HideAndDontSave;
        }

        image.sprite = solidFillSprite;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.raycastTarget = false;
    }

    /// <summary>Keeps the clock at full time until Release. Call before Start (e.g. from another Awake).</summary>
    public void Hold() { held = true; }

    public void Release() { held = false; }

    void Start()
    {
        timeRemaining = totalTime;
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
        else
        {
            isRunning = false;
            GameOver();
        }
    }

    void UpdateTimerUI()
    {
        float progress = totalTime > 0f ? Mathf.Clamp01(timeRemaining / totalTime) : 0f;

        if (timerFill != null)
        {
            timerFill.fillAmount = progress;
            timerFill.color = progress > 0.5f ? normalColor :
                progress > 0.2f ? warningColor : dangerColor;
        }

        // Hiển thị phút và giây
        int minutes = Mathf.FloorToInt(timeRemaining / 60);
        int seconds = Mathf.FloorToInt(timeRemaining % 60);

        if (timerText != null)
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    void GameOver()
    {
        if (timerText != null) timerText.text = "00:00";
        Finished?.Invoke();
        Debug.Log("HẾT THỜI GIAN!");
    }
}
