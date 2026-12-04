
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class SettingsMenuController : MonoBehaviour
{
    [Header("Pause Panel")]
    public GameObject pausePanel;

    [Header("Settings Panel")]
    public GameObject settingsPanel;

    [Header("Sliders")]
    public Slider sensitivitySlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Value Texts")]
    public TMP_Text sensitivityValue;
    public TMP_Text musicValue;
    public TMP_Text sfxValue;

    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    private const string SensitivityKey = "Sensitivity";
    private const string MusicKey = "MusicVolume";
    private const string SFXKey = "SFXVolume";
    private const float MinSensitivity = 0.1f;
    private const float MaxSensitivity = 3f;

    public static float CursorSensitivity { get; private set; } = 1f;

    private bool isLoading;

    public static AudioMixerGroup SFXOutputGroup { get; private set; }

    private void Awake()
    {
        SFXOutputGroup = null;
        if (audioMixer == null) return;

        AudioMixerGroup[] groups = audioMixer.FindMatchingGroups("SFX");
        if (groups.Length > 0) SFXOutputGroup = groups[0];
    }

    private void Start()
    {
        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            var changed = sfxSlider.onValueChanged;
            bool bound = false;
            for (int i = 0; i < changed.GetPersistentEventCount(); i++)
                bound |= changed.GetPersistentTarget(i) == this && changed.GetPersistentMethodName(i) == nameof(UpdateSFX);
            if (!bound) changed.AddListener(UpdateSFX);
        }
        LoadSettings();
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);

        // Không thay đổi Time.timeScale ở đây.
        // Nếu đang mở từ Pause Menu, game vẫn tiếp tục tạm dừng.
        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    private void LoadSettings()
    {
        isLoading = true;

        float sensitivity = Mathf.Clamp(
            PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
        float music = PlayerPrefs.GetFloat(MusicKey, 1f);
        float sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SFXKey, 1f));

        if (sensitivitySlider != null) sensitivitySlider.value = sensitivity;
        if (musicSlider != null) musicSlider.value = music;
        if (sfxSlider != null) sfxSlider.value = sfx;

        isLoading = false;

        UpdateSensitivity(sensitivity);
        UpdateMusic(music);
        UpdateSFX(sfx);
    }

    public void UpdateSensitivity(float value)
    {
        value = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
        CursorSensitivity = value;

        if (sensitivityValue != null)
            sensitivityValue.text = value.ToString("0.0") + "x";

        if (!isLoading)
        {
            PlayerPrefs.SetFloat(SensitivityKey, value);
            PlayerPrefs.Save();
        }
    }

    public void UpdateMusic(float value)
    {
        SetMixerVolume("MusicVolume", value);

        if (musicValue != null)
            musicValue.text = Mathf.RoundToInt(value * 100) + "%";

        if (!isLoading)
        {
            PlayerPrefs.SetFloat(MusicKey, value);
            PlayerPrefs.Save();
        }
    }

    public void UpdateSFX(float value)
    {
        value = Mathf.Clamp01(value);
        SetMixerVolume("SFXVolume", value);

        if (sfxValue != null)
            sfxValue.text = Mathf.RoundToInt(value * 100) + "%";

        if (!isLoading)
        {
            PlayerPrefs.SetFloat(SFXKey, value);
            PlayerPrefs.Save();
        }
    }

    private void SetMixerVolume(string parameter, float value)
    {
        if (audioMixer == null) return;

        float decibels = value <= 0.0001f
            ? -80f
            : Mathf.Log10(value) * 20f;

        audioMixer.SetFloat(parameter, decibels);
    }
}
