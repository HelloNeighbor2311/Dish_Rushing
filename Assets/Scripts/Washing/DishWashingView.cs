using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Maps washing controls to the station and displays the current bowl's state.
/// </summary>
public class DishWashingView : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private RawImage plateImage;
    [SerializeField] private RawImage dirtImage;
    [SerializeField] private RectTransform sponge;
    [SerializeField] private RawImage waterOverlay;
    [SerializeField] private RawImage soapPourOverlay;
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private TMP_Text counterText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Image rinseFill;
    [SerializeField] private TMP_Text rinseLabel;
    [SerializeField] private DishWashingVfxController vfxController;
    [SerializeField] private MusicBeatClock beatClock;

    [Header("Scrubbing (in dirt-grid pixels, grid is 128 wide)")]
    [SerializeField] private float brushRadius = 9f;
    [SerializeField] private int brushStrength = 110;
    [SerializeField] private float brushSpacing = 3f;

    [Header("Feedback")]
    [SerializeField] private Color dirtColor = new Color32(120, 82, 45, 255);
    [SerializeField] private Color dirtSpeckleColor = new Color32(92, 60, 34, 255);
    [SerializeField] private Color dirtyBarColor = new Color32(240, 68, 68, 255);
    [SerializeField] private Color halfBarColor = new Color32(255, 194, 71, 255);
    [SerializeField] private Color cleanBarColor = new Color32(54, 201, 165, 255);
    [SerializeField] private Color cleanTextColor = new Color32(24, 110, 72, 255);
    [SerializeField] private Color dirtyTextColor = new Color32(176, 38, 30, 255);
    [SerializeField] private float feedbackSeconds = 0.9f;
    [SerializeField] private float closeDelayWhenEmpty = 0.8f;

    private Dishwasher dishwasher;
    private DirtMask shownMask;
    private Texture2D dirtTexture;
    private Color32[] dirtPixels;
    private RectTransform dirtRect;
    private bool stroking;
    private double waterStartedAt;
    private double rinseStartedAt = -1;
    private bool rinseCuePlayed;
    private AudioSource rinseAudio;
    private AudioClip rinseCue;
    private bool hasScrubMousePosition;
    private Vector2 previousMousePosition;
    private Vector2 scrubMousePosition;
    private int lastFinishFrame = -1;
    private float feedbackUntil;
    private float closeAt = -1f;

    private void Awake()
    {
        dirtRect = dirtImage.rectTransform;
        dirtTexture = new Texture2D(DirtMask.Size, DirtMask.Size, TextureFormat.RGBA32, false);
        dirtTexture.filterMode = FilterMode.Point;
        dirtPixels = new Color32[DirtMask.Size * DirtMask.Size];
        dirtImage.texture = dirtTexture;
        closeButton.onClick.AddListener(OnCloseClicked);
        if (vfxController == null) vfxController = GetComponentInChildren<DishWashingVfxController>(true);
        if (beatClock == null) beatClock = GetComponent<MusicBeatClock>() ?? gameObject.AddComponent<MusicBeatClock>();
    }

    private void OnDestroy()
    {
        Destroy(dirtTexture);
        if (rinseCue != null) Destroy(rinseCue);
    }

    public void Show(Dishwasher station)
    {
        dishwasher = station;
        shownMask = null;
        hasScrubMousePosition = false;
        stroking = false;
        closeAt = -1f;
        feedbackText.text = "";
        beatClock?.ResetBeatConsumption();
        vfxController?.ResetAll();
        AudioManager.Instance?.SetAmbientDuck(true);
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide()
    {
        rinseStartedAt = -1;
        vfxController?.ResetAll();
        AudioManager.Instance?.SetAmbientDuck(false);
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (feedbackText.text.Length > 0 && Time.unscaledTime >= feedbackUntil)
        {
            feedbackText.text = "";
        }

        if (closeAt >= 0f)
        {
            if (Time.unscaledTime >= closeAt) DishWashingMode.CloseCurrent();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (shownMask == null || dishwasher.IsOutputFull ||
            (GameManager.Instance != null && !GameManager.Instance.CanPlay))
        {
            SetWaterFlow(false);
            return;
        }
        if (keyboard != null && keyboard.qKey.wasPressedThisFrame && dishwasher.AddSoapDose())
        {
            vfxController?.PlaySoapPour();
            RefreshCounter();
            rinseStartedAt = -1;
            stroking = false;
            hasScrubMousePosition = false;
            sponge.gameObject.SetActive(false);
            SetWaterFlow(false);
            RefreshRinse();
            SetFeedback("Đang thêm nước rửa bát…", true);
        }

        if (UpdateSoapPour()) return;

        UpdateRinse();
        if (rinseStartedAt < 0) Scrub();
        SetWaterFlow(rinseStartedAt >= 0);
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && rinseStartedAt < 0)
            FinishBowl();
    }

    private bool UpdateSoapPour()
    {
        float progress = dishwasher.SoapPourProgress;
        bool pouring = progress < 1f;
        soapPourOverlay.enabled = pouring;
        if (pouring)
            soapPourOverlay.uvRect = WashFrameRect((int)(progress * 8));
        return pouring;
    }

    private void SetWaterFlow(bool active)
    {
        if (waterOverlay == null) return;
        if (active && !waterOverlay.enabled)
            waterStartedAt = Time.unscaledTimeAsDouble;
        waterOverlay.enabled = active;
        if (!active) return;

        const float framesPerSecond = 12f;
        int frame = (int)((Time.unscaledTimeAsDouble - waterStartedAt) * framesPerSecond) % 8;
        waterOverlay.uvRect = WashFrameRect(frame);
    }

    // Both sheets read left to right, starting on the top row. UVs start at the bottom.
    private static Rect WashFrameRect(int frame)
    {
        const int columns = 4, rows = 2;
        return new Rect((frame % columns) / (float)columns,
            1f - (1 + frame / columns) / (float)rows, 1f / columns, 1f / rows);
    }

    private void UpdateRinse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || (rinseStartedAt >= 0 && !mouse.rightButton.isPressed && !mouse.rightButton.wasReleasedThisFrame))
        {
            rinseStartedAt = -1;
            RefreshRinse();
            return;
        }

        double now = Time.unscaledTimeAsDouble;
        if (rinseStartedAt < 0 && mouse.rightButton.isPressed)
        {
            rinseStartedAt = now;
            rinseCuePlayed = false;
            stroking = false;
            sponge.gameObject.SetActive(false);
        }
        if (rinseStartedAt < 0) return;

        double duration = now - rinseStartedAt;
        if (mouse.rightButton.wasReleasedThisFrame)
        {
            dishwasher.CurrentBowl.Rinse(duration);
            if (dishwasher.CurrentBowl.IsPerfectRinse)
                vfxController?.PlayPerfectRinse();
            rinseStartedAt = -1;
            UpdateProgress();
            RefreshRinse();
            return;
        }

        SetRinseMeter(duration);
        if (duration >= BowlWash.MinimumRinse && !rinseCuePlayed)
        {
            rinseCuePlayed = true;
            if (duration <= BowlWash.PerfectRinseEnd) PlayRinseCue();
        }
    }

    private void SetRinseMeter(double duration)
    {
        bool inWindow = duration >= BowlWash.MinimumRinse && duration <= BowlWash.PerfectRinseEnd;
        if (rinseFill != null)
        {
            var anchor = rinseFill.rectTransform.anchorMax;
            anchor.x = Mathf.Clamp01((float)(duration / BowlWash.PerfectRinseEnd));
            rinseFill.rectTransform.anchorMax = anchor;
            rinseFill.color = inWindow ? cleanBarColor : halfBarColor;
        }
        if (rinseLabel != null)
        {
            string cue = inWindow ? "Thả vòi ngay!" : duration > BowlWash.PerfectRinseEnd ? "Đã qua nhịp hoàn hảo" : "Đang tráng…";
            rinseLabel.text = $"{cue} ({duration:0.00} s)";
        }
    }

    private void PlayRinseCue()
    {
        if (rinseCue == null)
        {
            const int sampleRate = 22050;
            var samples = new float[2205];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = 0.18f * Mathf.Sin(2f * Mathf.PI * 960f * i / sampleRate) * (1f - (float)i / samples.Length);
            rinseCue = AudioClip.Create("Rinse timing cue", samples.Length, 1, sampleRate, false);
            rinseCue.SetData(samples, 0);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(rinseCue, 0.7f, 1f, 1f, 0f, ignoreListenerPause: true);
            return;
        }
        if (rinseAudio == null) rinseAudio = gameObject.AddComponent<AudioSource>();
        rinseAudio.PlayOneShot(rinseCue);
    }

    private void Scrub()
    {
        Mouse mouse = Mouse.current;
        bool scrubbing = shownMask != null && mouse != null && mouse.leftButton.isPressed;
        sponge.gameObject.SetActive(scrubbing);
        if (!scrubbing)
        {
            stroking = false;
            hasScrubMousePosition = false;
            return;
        }

        Vector2 mousePosition = mouse.position.ReadValue();
        if (!hasScrubMousePosition)
        {
            previousMousePosition = mousePosition;
            scrubMousePosition = mousePosition;
            hasScrubMousePosition = true;
        }
        else
        {
            Vector2 mouseDelta = mousePosition - previousMousePosition;
            scrubMousePosition += mouseDelta * SettingsMenuController.CursorSensitivity;
            scrubMousePosition.x = Mathf.Clamp(scrubMousePosition.x, 0f, Screen.width);
            scrubMousePosition.y = Mathf.Clamp(scrubMousePosition.y, 0f, Screen.height);
            previousMousePosition = mousePosition;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dirtRect, scrubMousePosition, null, out Vector2 local))
        {
            stroking = false;
            return;
        }

        // The sponge is a child of the dirt image, so it shares this local space.
        sponge.anchoredPosition = local;

        Rect rect = dirtRect.rect;
        Vector2 point = new Vector2(
            (local.x - rect.xMin) / rect.width * DirtMask.Size,
            (local.y - rect.yMin) / rect.height * DirtMask.Size);
        if (!rect.Contains(local))
        {
            stroking = false;
            sponge.gameObject.SetActive(false);
            return;
        }

        bool wasRinsed = dishwasher.CurrentBowl.IsRinsed;
        bool hasSoap = dishwasher.CurrentBowl.HasSoap;
        float beatAccuracy = 0f;
        bool canBeat = hasSoap && beatClock != null && beatClock.IsOnBeat(out beatAccuracy);
        int effectiveStrength = canBeat ? brushStrength + 20 : brushStrength;
        bool changed = dishwasher.Scrub(point, brushRadius, effectiveStrength, brushSpacing, !stroking);
        stroking = true;
        if (changed)
        {
            bool beatHit = canBeat && beatClock.TryConsumeCurrentBeat();
            vfxController?.PlayScrub(local, hasSoap, beatHit, beatAccuracy);
            UploadDirt();
            UpdateProgress();
            RefreshCounter();
            RefreshRinse();
            if (wasRinsed) SetFeedback("Chà thêm rồi, tráng lại nhé!", false);
        }
    }

    private void FinishBowl()
    {
        if (dishwasher.DirtyBowls == 0 || lastFinishFrame == Time.frameCount) return;
        lastFinishFrame = Time.frameCount;

        WashOutcome outcome = dishwasher.SubmitCurrentBowl(out int moneyChange);
        if (!isActiveAndEnabled || outcome == WashOutcome.None) return;
        if (outcome == WashOutcome.NeedsMore)
        {
            SetFeedback("Cần rửa thêm", false);
            return;
        }
        if (outcome == WashOutcome.OutputFull)
        {
            SetFeedback("Bồn đầy. Ra quán lấy bát bằng F.", false);
            return;
        }

        string message = outcome switch
        {
            WashOutcome.Rejected => moneyChange < 0 ? $"Bát hỏng ({moneyChange} tiền)" : "Bát hỏng (+1 lỗi)",
            WashOutcome.Perfect => "Hoàn hảo! Chờ giao",
            _ => "Đạt chuẩn. Chờ giao"
        };
        SetFeedback(message, outcome != WashOutcome.Rejected);
        Refresh();
        if (dishwasher.IsOutputFull) closeAt = Time.unscaledTime + closeDelayWhenEmpty;
    }

    private void SetFeedback(string message, bool positive)
    {
        feedbackText.text = message;
        feedbackText.color = positive ? cleanTextColor : dirtyTextColor;
        feedbackUntil = Time.unscaledTime + feedbackSeconds;
    }

    // Shows the dishwasher's current bowl, or the empty state when none is left.
    private void Refresh()
    {
        SetWaterFlow(false);
        UpdateSoapPour();
        shownMask = dishwasher.CurrentMask;
        rinseStartedAt = -1;
        stroking = false;
        sponge.gameObject.SetActive(false);
        bool hasBowl = shownMask != null;
        plateImage.enabled = hasBowl;
        dirtImage.enabled = hasBowl;
        RefreshCounter();
        if (hasBowl)
        {
            UploadDirt();
        }
        if (dishwasher.IsOutputFull || !hasBowl)
            closeAt = Time.unscaledTime + closeDelayWhenEmpty;
        UpdateProgress();
        RefreshRinse();
    }

    private void RefreshCounter()
    {
        counterText.text = dishwasher.IsOutputFull
            ? "Bồn đầy 4 bát sạch • Ra quán và nhấn F"
            : $"Bát bẩn: {dishwasher.DirtyBowls}  |  Chờ giao: {dishwasher.WaitingBowls}/4  |  Xà phòng: {dishwasher.SoapLeft}/2";
    }

    private void RefreshRinse()
    {
        bool rinsed = dishwasher.CurrentBowl?.IsRinsed == true;
        if (rinseFill != null)
        {
            rinseFill.rectTransform.anchorMax = new Vector2(rinsed ? 1f : 0f, 1f);
            rinseFill.color = cleanBarColor;
        }
        if (rinseLabel != null)
            rinseLabel.text = rinsed ? "Đã tráng • Space để nộp" : "Giữ chuột phải để tráng • Thả ở 1,00–1,20 s";
    }

    private void UploadDirt()
    {
        byte[] values = shownMask.Values;
        Color32 main = dirtColor;
        Color32 speckle = dirtSpeckleColor;
        for (int i = 0; i < values.Length; i++)
        {
            // A fixed scatter of darker pixels so the stain does not look flat.
            Color32 color = ((uint)i * 2654435761u >> 28) < 3 ? speckle : main;
            color.a = values[i];
            dirtPixels[i] = color;
        }
        dirtTexture.SetPixels32(dirtPixels);
        dirtTexture.Apply(false);
    }

    private void UpdateProgress()
    {
        float ratio = dishwasher.CurrentBowl?.Mask.CleanRatio ?? 0f;
        progressFill.anchorMax = new Vector2(ratio, 1f);
        // Red -> yellow -> green, the same colors as the shift timer.
        progressFillImage.color = ratio < 0.5f
            ? Color.Lerp(dirtyBarColor, halfBarColor, ratio * 2f)
            : Color.Lerp(halfBarColor, cleanBarColor, ratio * 2f - 1f);
    }

    private void OnCloseClicked()
    {
        Deselect();
        DishWashingMode.CloseCurrent();
    }

    // E is "Submit" in the UI action map: a button left selected would be pressed again by E.
    private static void Deselect()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
