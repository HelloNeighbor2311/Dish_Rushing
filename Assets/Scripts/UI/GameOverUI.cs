using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Shows the end-of-shift result using the <c>Resources/GameOverUI</c> prefab.</summary>
public sealed class GameOverUI : MonoBehaviour
{
    private enum FailureReason
    {
        None,
        TimeExpired,
        TooManyMistakes,
        QuotaNotMet
    }

    private const string PrefabResourcePath = "GameOverUI";

    [Header("Regular shift rules")]
    [SerializeField, Min(1)] private int requiredCleanBowls = 10;
    [FormerlySerializedAs("allowedBrokenBowls")]
    [SerializeField, Min(0)] private int allowedMistakes = 3;
    [SerializeField] private CountDownTime shiftTimer;

    private bool isGameOver;
    private LevelConfigSO levelConfig;
    private TutorialController tutorial;
    private GameOverView view;
    private AudioSource resultAudio;
    private AudioClip winClip;
    private AudioClip loseClip;
    private Sprite fireworkSprite;
    private Coroutine fireworksRoutine;

    public void Configure(LevelConfigSO config)
    {
        if (config == null) return;
        levelConfig = config;
        requiredCleanBowls = Mathf.Max(0, config.requiredCleanBowls);
        allowedMistakes = Mathf.Max(0, config.allowedMistakes);
    }

    private void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameOverUI requires a GameManager in the scene.", this);
            enabled = false;
            return;
        }

        if (shiftTimer == null)
            shiftTimer = FindFirstObjectByType<CountDownTime>();
        tutorial = FindFirstObjectByType<TutorialController>();

        GameManager.Instance.Changed += OnShiftProgress;
        if (shiftTimer != null)
            shiftTimer.Finished += OnTimeFinished;
        else
            Debug.LogError("GameOverUI could not find the shift timer.", this);

        InitializeView();
    }

    private void OnDestroy()
    {
        if (fireworksRoutine != null) StopCoroutine(fireworksRoutine);
        if (winClip != null) Destroy(winClip);
        if (loseClip != null) Destroy(loseClip);
        if (fireworkSprite != null)
        {
            Texture2D texture = fireworkSprite.texture;
            Destroy(fireworkSprite);
            if (texture != null) Destroy(texture);
        }
        if (GameManager.Instance != null)
            GameManager.Instance.Changed -= OnShiftProgress;
        if (shiftTimer != null)
            shiftTimer.Finished -= OnTimeFinished;
    }

    private void OnShiftProgress()
    {
        if (isGameOver || (tutorial != null && tutorial.IsHoldingShift)) return;

        var manager = GameManager.Instance;
        LevelConfigSO activeLevel = ActiveLevel();
        bool endsOnQuota = activeLevel == null || activeLevel.shiftEndsOnQuota;

        if (activeLevel != null && activeLevel.mode == ShiftMode.Hell)
        {
            EvaluateHell(activeLevel);
            return;
        }
        if (shiftTimer != null && shiftTimer.TimeRemaining <= 0f)
            EvaluateTimeExpired();
        else if (manager.TotalMistakes > allowedMistakes)
            EndShift(false, FailureReason.TooManyMistakes);
        else if (endsOnQuota && manager.DeliveredBowls >= requiredCleanBowls)
            EndShift(true, FailureReason.None);
    }

    private void OnTimeFinished()
    {
        EvaluateTimeExpired();
    }

    private void EvaluateTimeExpired()
    {
        if (isGameOver) return;
        var manager = GameManager.Instance;
        LevelConfigSO activeLevel = ActiveLevel();

        if (activeLevel != null && activeLevel.mode == ShiftMode.Hell)
        {
            EvaluateHell(activeLevel);
        }
        else if (activeLevel != null && activeLevel.mode == ShiftMode.RushHour)
        {
            bool won = manager != null && manager.Money >= activeLevel.targetWinMoney;
            EndShift(won, won ? FailureReason.None : FailureReason.QuotaNotMet);
        }
        else
        {
            EndShift(false, FailureReason.TimeExpired);
        }
    }

    private void EvaluateHell(LevelConfigSO level)
    {
        var manager = GameManager.Instance;
        if (manager == null) return;
        var result = HellShiftRules.Evaluate(manager.DeliveredBowls, requiredCleanBowls,
            manager.BrokenBowls, allowedMistakes, shiftTimer != null ? shiftTimer.TimeRemaining : 0f);
        if (result == HellShiftRules.Result.InProgress) return;
        EndShift(result == HellShiftRules.Result.Won,
            result == HellShiftRules.Result.TooManyBroken ? FailureReason.TooManyMistakes :
            result == HellShiftRules.Result.TimeExpired ? FailureReason.TimeExpired : FailureReason.None);
    }

    private LevelConfigSO ActiveLevel() => levelConfig != null ? levelConfig : GameSessionState.CurrentLevel;

    private void EndShift(bool won, FailureReason failureReason)
    {
        isGameOver = true;
        var manager = GameManager.Instance;
        manager.MarkShiftEnded();
        DishWashingMode.CloseCurrent();
        if (ActiveLevel() != null && ActiveLevel().mode == ShiftMode.Hell) DialogueBox.Close();
        Time.timeScale = 0f;
        if (InputModeManager.instance != null)
            InputModeManager.instance.EnterUIMode();
        if (GameInput.instance != null)
            GameInput.instance.enabled = false;

        AudioManager.Instance?.StopAmbience(0.4f);

        if (view == null)
            InitializeView();

        LevelConfigSO activeLevel = ActiveLevel();
        bool endsOnQuota = activeLevel == null || activeLevel.shiftEndsOnQuota;
        bool isRushHour = activeLevel != null && activeLevel.mode == ShiftMode.RushHour;

        string reasonLine = failureReason switch
        {
            FailureReason.TimeExpired => "Hết giờ trước khi giao đủ bát.",
            FailureReason.TooManyMistakes => "Quá số lỗi cho phép.",
            FailureReason.QuotaNotMet => $"Chưa đạt chỉ tiêu giờ cao điểm ({manager.Money}/{(activeLevel != null ? activeLevel.targetWinMoney : 0)} xu).",
            _ => string.Empty
        };

        string deliveredDisplay = endsOnQuota
            ? $"{manager.DeliveredBowls}/{requiredCleanBowls}"
            : $"{manager.DeliveredBowls} bát";

        bool isHell = activeLevel != null && activeLevel.mode == ShiftMode.Hell;
        if (isHell && failureReason == FailureReason.TooManyMistakes)
            reasonLine = "Hell: đã vượt giới hạn bát vỡ.";
        string rankOrBestText = string.Empty;
        if (won && isHell)
        {
            GameSessionState.CompleteHell();
            rankOrBestText = "HOÀN THÀNH HELL • Kết thúc chuỗi ca chính!";
        }
        else if (won && !isRushHour)
        {
            GameSessionState.UnlockRushHour();
        }
        else if (won && isRushHour)
        {
            GameSessionState.UnlockHell();
            int stars = GameSessionState.CalculateRushHourStars(manager.Money, activeLevel);
            bool newBest = GameSessionState.RecordRushHourWin(manager.Money, stars, out int bestMoney, out _);
            rankOrBestText = $"★ {stars}/3  |  Kỷ lục: {bestMoney} xu  |  Đã mở khóa ca Hell!" +
                             (newBest ? " (KỶ LỤC MỚI!)" : string.Empty);
        }

        if (view != null)
        {
            view.ShowResult(
                won,
                reasonLine,
                deliveredDisplay,
                manager.PendingDelivery.ToString(),
                isHell ? $"Vỡ {manager.BrokenBowls}/{allowedMistakes} (bát bẩn không tính tiến độ: {manager.RejectedBowls})" :
                    $"{manager.TotalMistakes}/{allowedMistakes} (hỏng {manager.RejectedBowls}, vỡ {manager.BrokenBowls})",
                manager.Money.ToString(),
                GameSessionState.HasNextLevel,
                rankOrBestText);
        }

        AudioClip clip = won ? winClip : loseClip;
        if (clip != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(clip, 1f, 1f, 1f, 0f, ignoreListenerPause: true);
            else if (resultAudio != null)
                resultAudio.PlayOneShot(clip);
        }

        if (won && view != null && view.FireworksLayer != null)
            fireworksRoutine = StartCoroutine(PlayFireworks());
    }

    private void InitializeView()
    {
        if (view == null)
        {
            GameOverView prefab = Resources.Load<GameOverView>(PrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"Missing prefab at Resources/{PrefabResourcePath}.prefab", this);
                return;
            }
            view = Instantiate(prefab);
            view.name = "GameOverUI";
            view.BindButtons(RestartGame, GoToNextLevel, ReturnToMenu);
            view.Hide();
        }

        if (AudioManager.Instance == null && resultAudio == null)
        {
            resultAudio = view.gameObject.AddComponent<AudioSource>();
            resultAudio.playOnAwake = false;
            resultAudio.spatialBlend = 0f;
            resultAudio.ignoreListenerPause = true;
            resultAudio.outputAudioMixerGroup = SettingsMenuController.SFXOutputGroup;
        }

        if (winClip == null)
            winClip = CreateResultClip("GameOverWinChime", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f }, 0.17f, true);
        if (loseClip == null)
            loseClip = CreateResultClip("GameOverLoseCue", new[] { 392f, 329.63f, 261.63f, 196f }, 0.27f, false);
        if (fireworkSprite == null)
            fireworkSprite = CreateFireworkSprite();
    }

    private void GoToNextLevel()
    {
        Time.timeScale = 1f;
        if (GameSessionState.AdvanceToNextLevel())
            SceneLoader.LoadScene(SceneLoader.SceneEnum.GamePlay);
        else if (view != null)
            view.ShowNextLevelNotice();
    }

    private IEnumerator PlayFireworks()
    {
        RectTransform fireworksLayer = view.FireworksLayer;
        RectTransform overlay = view.OverlayRect != null ? view.OverlayRect : (RectTransform)view.transform;
        Vector2 canvasSize = overlay.rect.size;
        float sideDistance = canvasSize.x * 0.34f;
        float height = canvasSize.y * 0.34f;
        for (int burst = 0; burst < 9; burst++)
        {
            float side = burst % 2 == 0 ? -1f : 1f;
            Vector2 center = new Vector2(
                side * Random.Range(sideDistance * 0.45f, sideDistance),
                Random.Range(height * 0.45f, height));
            SpawnFireworkBurst(fireworksLayer, center);
            yield return new WaitForSecondsRealtime(0.38f);
        }
        fireworksRoutine = null;
    }

    private void SpawnFireworkBurst(RectTransform fireworksLayer, Vector2 center)
    {
        Color[] colors =
        {
            new Color32(255, 205, 67, 255), new Color32(255, 91, 77, 255),
            new Color32(74, 210, 176, 255), new Color32(106, 164, 255, 255),
            new Color32(255, 130, 205, 255), Color.white
        };
        const int particleCount = 30;
        for (int i = 0; i < particleCount; i++)
        {
            float angle = (Mathf.PI * 2f * i / particleCount) + Random.Range(-0.09f, 0.09f);
            float speed = Random.Range(150f, 390f);
            Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            var particleObject = new GameObject("FireworkSpark", typeof(RectTransform), typeof(Image));
            var rect = particleObject.GetComponent<RectTransform>();
            rect.SetParent(fireworksLayer, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            float size = Random.Range(7f, 14f);
            rect.sizeDelta = new Vector2(size, size);
            var image = particleObject.GetComponent<Image>();
            image.sprite = fireworkSprite;
            image.color = colors[Random.Range(0, colors.Length)];
            image.raycastTarget = false;
            StartCoroutine(AnimateSpark(rect, image, velocity, Random.Range(1.1f, 1.7f)));
        }
    }

    private static IEnumerator AnimateSpark(RectTransform rect, Image image, Vector2 velocity, float lifetime)
    {
        float elapsed = 0f;
        while (elapsed < lifetime && rect != null && image != null)
        {
            float delta = Time.unscaledDeltaTime;
            elapsed += delta;
            rect.anchoredPosition += velocity * delta;
            velocity.y -= 250f * delta;
            Color color = image.color;
            color.a = Mathf.Clamp01(1f - elapsed / lifetime);
            image.color = color;
            yield return null;
        }
        if (rect != null) Destroy(rect.gameObject);
    }

    private static Sprite CreateFireworkSprite()
    {
        const int textureSize = 32;
        var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            name = "GameOverFireworkSpark",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[textureSize * textureSize];
        Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
        float radius = textureSize * 0.46f;
        for (int y = 0; y < textureSize; y++)
        for (int x = 0; x < textureSize; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center);
            byte alpha = (byte)(Mathf.Clamp01(radius + 0.75f - distance) * 255f);
            pixels[y * textureSize + x] = new Color32(255, 255, 255, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, textureSize, textureSize), new Vector2(0.5f, 0.5f));
    }

    private static AudioClip CreateResultClip(string clipName, float[] notes, float noteDuration, bool bright)
    {
        int sampleRate = AudioSettings.outputSampleRate;
        int noteSamples = Mathf.Max(1, Mathf.RoundToInt(noteDuration * sampleRate));
        int sampleCount = noteSamples * notes.Length;
        var samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            int noteIndex = i / noteSamples;
            float noteTime = (i % noteSamples) / (float)sampleRate;
            float frequency = notes[noteIndex];
            float envelope = Mathf.Min(1f, noteTime * 45f) * Mathf.Exp(-noteTime * (bright ? 3.8f : 2.4f));
            float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * noteTime);
            float overtone = Mathf.Sin(2f * Mathf.PI * frequency * 2f * noteTime) * (bright ? 0.32f : 0.12f);
            float lower = bright ? 0f : Mathf.Sin(2f * Mathf.PI * frequency * 0.5f * noteTime) * 0.22f;
            samples[i] = (fundamental * 0.65f + overtone + lower) * envelope * (bright ? 0.42f : 0.48f);
        }
        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static void RestartGame()
    {
        Time.timeScale = 1f;
        SceneLoader.LoadScene(SceneLoader.SceneEnum.GamePlay);
    }

    private static void ReturnToMenu()
    {
        AudioManager.Instance?.StopAmbience(0f);
        Time.timeScale = 1f;
        SceneLoader.LoadScene(SceneLoader.SceneEnum.MainMenu);
    }
}
