using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The close-up washing screen (prefab Resources/DishWashingUI). Hold the left mouse button and
/// move over the plate to scrub. Press Space to submit the current bowl, clean or dirty.
/// </summary>
public class DishWashingView : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private RawImage plateImage;
    [SerializeField] private RawImage dirtImage;
    [SerializeField] private RectTransform sponge;
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private TMP_Text counterText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private GameObject submitHint;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text washStatus;
    [SerializeField] private Image[] soapDrops;
    [SerializeField] private RectTransform rinseFill;
    [SerializeField] private AudioSource rinseChime;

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
    private float feedbackUntil;
    private float closeAt = -1f;
    private bool rinsing;
    private double rinseStarted;
    private bool chimed;
    private int foamLevel = -1;

    private void Awake()
    {
        dirtRect = dirtImage.rectTransform;
        dirtTexture = new Texture2D(DirtMask.Size, DirtMask.Size, TextureFormat.RGBA32, false);
        dirtTexture.filterMode = FilterMode.Point;
        dirtPixels = new Color32[DirtMask.Size * DirtMask.Size];
        dirtImage.texture = dirtTexture;
        closeButton.onClick.AddListener(OnCloseClicked);
    }

    private void OnDestroy()
    {
        Destroy(dirtTexture);
    }

    public void Show(Dishwasher station)
    {
        dishwasher = station;
        shownMask = null;
        stroking = false;
        closeAt = -1f;
        feedbackText.text = "";
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide()
    {
        rinsing = false;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            rinsing = false;
            stroking = false;
            return;
        }
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.fKey.wasPressedThisFrame && dishwasher.ReadyCount > 0)
        {
            DishWashingMode.CollectAndLeave(dishwasher);
            return;
        }
        if (feedbackText.text.Length > 0 && Time.unscaledTime >= feedbackUntil)
        {
            feedbackText.text = "";
        }

        if (closeAt >= 0f)
        {
            if (Time.unscaledTime >= closeAt) DishWashingMode.CloseCurrent();
            return;
        }

        if (shownMask == null) return;
        if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
        {
            dishwasher.PumpSoap();
            UpdateSoapDisplay();
            UpdateProgress();
        }
        if (HandleRinse()) return;
        Scrub();

        if (shownMask != null && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
        {
            FinishBowl();
        }
    }

    // Release the tap to grade the rinse. Holding past the highlighted interval still rinses the plate.
    private bool HandleRinse()
    {
        var mouse = Mouse.current;
        if (mouse == null) return false;
        if (mouse.rightButton.wasPressedThisFrame)
        {
            rinsing = true;
            rinseStarted = Time.timeAsDouble;
            stroking = false;
            chimed = false;
            sponge.gameObject.SetActive(false);
        }
        if (!rinsing) return false;
        float seconds = (float)(Time.timeAsDouble - rinseStarted);
        float fraction = Mathf.Clamp01(seconds / BowlWash.RinseSeconds);
        rinseFill.anchorMax = new Vector2(Mathf.Clamp01(seconds / 1.5f), 1f);
        if (!chimed && seconds >= BowlWash.RinseSeconds)
        {
            rinseChime.Play();
            chimed = true;
        }
        int nextFoam = Mathf.RoundToInt((1f - fraction) * 10f);
        if (nextFoam != foamLevel) UploadDirt(nextFoam);
        washStatus.text = seconds < BowlWash.RinseSeconds ? "Đang tráng…" :
            seconds <= BowlWash.PerfectEnd ? "Thả vòi ngay!" : "Đã đủ nước";
        if (mouse.rightButton.isPressed) return true;

        rinsing = false;
        dishwasher.CurrentWash.FinishRinse(seconds);
        UpdateProgress();
        UploadDirt();
        return false;
    }

    private void Scrub()
    {
        Mouse mouse = Mouse.current;
        bool scrubbing = shownMask != null && mouse != null && mouse.leftButton.isPressed;
        sponge.gameObject.SetActive(scrubbing);
        if (!scrubbing)
        {
            stroking = false;
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dirtRect, mouse.position.ReadValue(), null, out Vector2 local))
        {
            return;
        }

        // The sponge is a child of the dirt image, so it shares this local space.
        sponge.anchoredPosition = local;

        Rect rect = dirtRect.rect;
        Vector2 point = new Vector2(
            (local.x - rect.xMin) / rect.width * DirtMask.Size,
            (local.y - rect.yMin) / rect.height * DirtMask.Size);

        var center = Vector2.one * (DirtMask.Size / 2f);
        if ((point - center).sqrMagnitude > DirtMask.PlateRadius * DirtMask.PlateRadius)
        {
            stroking = false;
            return;
        }
        var bowl = dishwasher.CurrentWash;
        bool alreadySoaped = bowl.Soaped;
        if (!dishwasher.StartScrubbing())
        {
            stroking = false;
            return;
        }
        bool appliedSoap = !alreadySoaped && bowl.Soaped;
        if (appliedSoap) UpdateSoapDisplay();
        bool changed = stroking
            ? shownMask.ContinueStroke(point, brushRadius, brushStrength, brushSpacing, bowl.ScrubDirtFloor)
            : shownMask.BeginStroke(point, brushRadius, brushStrength, bowl.ScrubDirtFloor);
        stroking = true;
        if (changed || appliedSoap)
        {
            bowl.Scrubbed();
            UploadDirt();
            UpdateProgress();
        }
    }

    private void FinishBowl()
    {
        WashResult result = dishwasher.SubmitBowl();
        feedbackText.text = result switch
        {
            WashResult.NeedsWork => "Cần rửa thêm",
            WashResult.Rejected => "Nộp quá bẩn! +1 lỗi",
            WashResult.Perfect => "Hoàn hảo! Chờ giao",
            _ => "Đạt chuẩn · Chờ giao"
        };
        feedbackText.color = result == WashResult.Clean || result == WashResult.Perfect ? cleanTextColor : dirtyTextColor;
        feedbackUntil = Time.unscaledTime + feedbackSeconds;
        if (result != WashResult.NeedsWork) Refresh();
    }

    // Shows the dishwasher's current bowl, or the empty state when none is left.
    private void Refresh()
    {
        shownMask = dishwasher.RackFull ? null : dishwasher.CurrentMask;
        rinsing = false;
        rinseFill.anchorMax = new Vector2(0f, 1f);
        UpdateSoapDisplay();
        stroking = false;
        sponge.gameObject.SetActive(false);
        bool hasBowl = shownMask != null;
        plateImage.enabled = hasBowl;
        dirtImage.enabled = hasBowl;
        submitHint.SetActive(hasBowl);
        counterText.text = $"Bát bẩn: {dishwasher.DirtyBowls}   |   Chờ giao: {dishwasher.ReadyCount}/{dishwasher.RackCapacity}";
        if (hasBowl)
        {
            UploadDirt();
        }
        else if (dishwasher.ReadyCount > 0)
        {
            counterText.text = (dishwasher.RackFull ? "Bồn đầy. " : "") + $"[F] Lấy {dishwasher.ReadyCount} bát ra kệ";
        }
        else
        {
            counterText.text = "Hết bát! Ra quán lấy thêm.";
            closeAt = Time.unscaledTime + closeDelayWhenEmpty;
        }
        UpdateProgress();
    }

    private void UpdateSoapDisplay()
    {
        for (int i = 0; i < soapDrops.Length; i++)
            soapDrops[i].color = i < dishwasher.SoapLeft ? new Color32(122, 225, 245, 255) : new Color32(94, 103, 109, 255);
    }

    private void UploadDirt(int foam = 10)
    {
        foamLevel = foam;
        bool bubbles = dishwasher.CurrentWash.Soaped && !dishwasher.CurrentWash.Rinsed;
        byte[] values = shownMask.Values;
        Color32 main = dirtColor;
        Color32 speckle = dirtSpeckleColor;
        for (int i = 0; i < values.Length; i++)
        {
            // A fixed scatter of darker pixels so the stain does not look flat.
            Color32 color = ((uint)i * 2654435761u >> 28) < 3 ? speckle : main;
            color.a = values[i];
            int x = i % DirtMask.Size - DirtMask.Size / 2;
            int y = i / DirtMask.Size - DirtMask.Size / 2;
            if (bubbles && color.a < 100 && x*x + y*y < DirtMask.PlateRadius * DirtMask.PlateRadius)
            {
                int dx = (x + 72 + ((y + 64) / 12 % 2) * 5) % 12 - 5;
                int dy = (y + 72) % 12 - 5;
                int distance = dx*dx + dy*dy;
                if (distance >= 5 && distance <= 10) color = new Color32(204, 244, 255, (byte)(foam * 20));
            }
            dirtPixels[i] = color;
        }
        dirtTexture.SetPixels32(dirtPixels);
        dirtTexture.Apply(false);
    }

    private void UpdateProgress()
    {
        float ratio = shownMask != null ? dishwasher.CurrentWash.CleanRatio : 0f;
        washStatus.text = shownMask == null ? (dishwasher.ReadyCount > 0 ? "Mang bát đến kệ sạch" : "") :
            !dishwasher.CurrentWash.Soaped ? (dishwasher.SoapLeft == 0 ? $"Chà khô · Còn bẩn {Mathf.RoundToInt(100f * (1f - ratio))}% · [Q] Xịt dầu" : "Đã có dầu · Chà bằng chuột trái") :
            dishwasher.CurrentWash.Rinsed ? $"Còn bẩn {Mathf.RoundToInt(100f * (1f - ratio))}%" :
            $"Đã chà {Mathf.RoundToInt(shownMask.CleanRatio * 100f)}% · Chưa tráng";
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
