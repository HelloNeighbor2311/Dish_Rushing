using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Hell briefing, exact finite bowl stock and one announced late reinforcement.</summary>
public sealed class HellShiftDirector : MonoBehaviour
{
    private LevelConfigSO config;
    private CountDownTime timer;
    private BowlSpawn bowls;
    private CustomerSpawner customers;
    private OwnerNpc owner;
    private TMP_Text banner;
    private GameObject hud;
    private int queuedBowls;
    private float extraAt;
    private int extraCount;
    private bool begun;
    private bool announced;
    private bool extraQueued;
    private bool midpointSaid;
    private float nextRetry;
    private float nextWarning;
    private float noticeUntil;

    public void Configure(LevelConfigSO level)
    {
        config = level;
        timer = FindFirstObjectByType<CountDownTime>();
        bowls = FindFirstObjectByType<BowlSpawn>();
        customers = FindFirstObjectByType<CustomerSpawner>();
        owner = FindFirstObjectByType<OwnerNpc>();
        timer?.Hold();
        bowls?.Hold();
        customers?.Hold();
    }

    private void Start()
    {
        if (config == null || timer == null || bowls == null) { enabled = false; return; }
        queuedBowls = Random.Range(config.hellInitialBowls.x, config.hellInitialBowls.y + 1);
        extraCount = Random.Range(2, 5);
        extraAt = Random.Range(90f, 120f);
        CreateHud();
        if (owner != null) owner.Silenced = true;
        DialogueBox.ShowChoice(new DialogueLine
        {
            speaker = "CA HELL",
            text = $"Giao {config.requiredCleanBowls} bát sạch trước {config.durationSeconds:0} giây. Được vỡ tối đa {config.allowedMistakes} bát. " +
                   $"Đầu ca có {queuedBowls} bát; thêm 2–4 bát một lần ở giây 90–120. " +
                   "Hao thể lực khi mang bát ×1,2. Không có nước hỗ trợ. Đứng nghỉ khi mệt!"
        }, new[] { "Bắt đầu ca Hell", "Về menu" }, choice =>
        {
            if (this == null) return;
            if (choice != 0) { SceneLoader.LoadScene(SceneLoader.SceneEnum.MainMenu); return; }
            begun = true;
            if (owner != null) owner.Silenced = false;
            SpawnQueued();
            timer.Release();
            // Automatic spawning stays held; Hell supplies an exact finite bowl budget.
            customers?.Release();
            Notice($"HELL • Giao đủ {config.requiredCleanBowls} bát • Được vỡ tối đa {config.allowedMistakes} • Không có nước hỗ trợ", 5f);
        });
    }

    private void Update()
    {
        if (!begun) return;
        if (GameManager.Instance == null || GameManager.Instance.ShiftEnded || timer.TimeRemaining <= 0f)
        {
            if (hud != null) hud.SetActive(false);
            return;
        }
        if (Time.timeScale <= 0f) return;
        float elapsed = timer.totalTime - timer.TimeRemaining;
        if (!midpointSaid && elapsed >= 50f)
        {
            midpointSaid = true;
            owner?.Say("Bình tĩnh, bê vừa sức rồi giao ngay khi bát sạch nhé!");
        }
        if (!announced && elapsed >= extraAt - 5f)
        {
            announced = true;
            Notice($"Sắp bổ sung {extraCount} bát sau 5 giây!", 5f);
            PlayWarning();
        }
        if (!extraQueued && elapsed >= extraAt)
        {
            extraQueued = true;
            queuedBowls += extraCount;
            Notice($"Bổ sung {extraCount} bát — nhớ quản lý thể lực!", 4f);
            owner?.Say("Đợt bát cuối rồi! Cẩn thận đừng làm vỡ nhé!");
        }
        if (queuedBowls > 0 && Time.time >= nextRetry) SpawnQueued();
        if (timer.TimeRemaining <= 20f && Time.time >= nextWarning)
        {
            nextWarning = Time.time + 5f;
            PlayWarning();
        }
        if (Time.time >= noticeUntil)
        {
            var game = GameManager.Instance;
            banner.text = $"HELL  |  Đã giao {game.DeliveredBowls}/{config.requiredCleanBowls}  |  Vỡ {game.BrokenBowls}/{config.allowedMistakes}" +
                (timer.TimeRemaining <= 20f ? "  |  SẮP HẾT GIỜ!" : "  |  Không có nước hỗ trợ");
        }
    }

    private void SpawnQueued()
    {
        queuedBowls -= bowls.SpawnExactBowls(queuedBowls);
        nextRetry = Time.time + 0.5f;
    }

    private void PlayWarning()
    {
        if (config.hellWarningClip != null) AudioManager.Instance?.PlaySfx(config.hellWarningClip, 0.45f);
    }

    private void Notice(string message, float seconds)
    {
        banner.text = message;
        noticeUntil = Time.time + seconds;
    }

    private void CreateHud()
    {
        hud = new GameObject("HellObjectiveHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 16;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        var panel = new GameObject("Objective", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(hud.transform, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 12f);
        rect.sizeDelta = new Vector2(840f, 42f);
        var image = panel.GetComponent<Image>();
        image.color = new Color32(106, 38, 29, 235);
        image.raycastTarget = false;
        banner = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        banner.transform.SetParent(panel.transform, false);
        banner.rectTransform.anchorMin = Vector2.zero;
        banner.rectTransform.anchorMax = Vector2.one;
        banner.rectTransform.sizeDelta = new Vector2(-16f, -4f);
        var dialogue = Resources.Load<DialogueBox>("DialogueUI");
        if (dialogue != null) banner.font = dialogue.GetComponentInChildren<TMP_Text>(true).font;
        banner.fontSize = 19f;
        banner.color = new Color32(255, 237, 189, 255);
        banner.alignment = TextAlignmentOptions.Center;
        banner.raycastTarget = false;
    }

    private void OnDestroy() { if (hud != null) Destroy(hud); }
}
