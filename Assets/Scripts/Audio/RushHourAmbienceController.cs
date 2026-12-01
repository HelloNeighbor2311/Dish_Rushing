using UnityEngine;

/// <summary>
/// Manages Rush-hour 2-layer ambience: continuous bed + randomized stereo-panned
/// dish clatter and distant Vietnamese eatery order calls.
/// </summary>
public sealed class RushHourAmbienceController : MonoBehaviour
{
    [SerializeField] private AudioClip[] clatterClips;
    [SerializeField] private AudioClip[] orderCallClips;

    private bool active;
    private bool isPaused;
    private bool inWave;
    private float nextClatterAt;
    private float nextOrderCallAt;

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.onGamePause += OnGamePaused;
            GameManager.Instance.onGameUnPause += OnGameUnpaused;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.onGamePause -= OnGamePaused;
            GameManager.Instance.onGameUnPause -= OnGameUnpaused;
        }
    }

    public void StartAmbience(LevelConfigSO config)
    {
        if (config == null || !config.enableRushAmbience)
        {
            active = false;
            AudioManager.Instance?.StopAmbience(0f);
            return;
        }

        active = true;
        isPaused = false;
        inWave = false;
        nextClatterAt = Random.Range(2.0f, 5.5f);
        nextOrderCallAt = Random.Range(5.0f, 10.0f);
        AudioManager.Instance?.StartAmbienceBed(config.ambientBedClip, 0.35f);
    }

    public void SetWaveActive(bool waveActive)
    {
        inWave = waveActive;
        if (waveActive && nextClatterAt > 2.5f)
            nextClatterAt = Random.Range(1.0f, 2.5f);
    }

    public void TriggerWaveCall()
    {
        if (!active || isPaused || orderCallClips == null || orderCallClips.Length == 0) return;
        PlayRandomOrderCall();
        nextOrderCallAt = Random.Range(5.0f, 10.0f);
    }

    public void StopAndFadeOut(float fadeSeconds = 0.4f)
    {
        active = false;
        inWave = false;
        AudioManager.Instance?.StopAmbience(fadeSeconds);
    }

    private void Update()
    {
        if (!active || isPaused || Time.timeScale <= 0f) return;
        if (GameManager.Instance != null && GameManager.Instance.ShiftEnded)
        {
            StopAndFadeOut(0.4f);
            return;
        }

        AudioManager.Instance?.SetAmbientDuck(DishWashingMode.IsOpen || DialogueBox.IsOpen);

        float dt = Time.deltaTime;
        nextClatterAt -= dt;
        if (nextClatterAt <= 0f)
        {
            PlayRandomClatter();
            nextClatterAt = inWave ? Random.Range(1.5f, 3.5f) : Random.Range(2.0f, 5.5f);
        }

        nextOrderCallAt -= dt;
        if (nextOrderCallAt <= 0f)
        {
            PlayRandomOrderCall();
            nextOrderCallAt = Random.Range(5.0f, 10.0f);
        }
    }

    private void PlayRandomClatter()
    {
        if (clatterClips == null || clatterClips.Length == 0 || AudioManager.Instance == null) return;
        AudioClip clip = clatterClips[Random.Range(0, clatterClips.Length)];
        AudioManager.Instance.PlayAmbientOneShot(clip, Random.Range(0.22f, 0.42f), 0.90f, 1.12f, Random.Range(-0.70f, 0.70f));
    }

    private void PlayRandomOrderCall()
    {
        if (orderCallClips == null || orderCallClips.Length == 0 || AudioManager.Instance == null) return;
        AudioClip clip = orderCallClips[Random.Range(0, orderCallClips.Length)];
        AudioManager.Instance.PlayAmbientOneShot(clip, Random.Range(0.18f, 0.35f), 0.95f, 1.05f, Random.Range(-0.80f, 0.80f));
    }

    private void OnGamePaused() => isPaused = true;
    private void OnGameUnpaused() => isPaused = false;
}
