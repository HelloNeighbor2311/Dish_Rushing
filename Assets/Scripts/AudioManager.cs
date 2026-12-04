using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    private const string MixerPath = "NewAudioMixer";
    private const int SfxPoolSize = 10;
    private const float DefaultAmbientBedVolume = 0.35f;

    [Header("Mixer")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup ambientGroup;

    [Header("Gameplay SFX Clips")]
    [SerializeField] private AudioClip[] footstepClips;

    private AudioSource musicSourceA;
    private AudioSource musicSourceB;
    private AudioSource[] sfxSources;
    private AudioSource ambientBedSource;
    private AudioSource ambientOneShotSource;
    private int sfxIndex;
    private bool isPaused;
    private bool hookedGameManager;
    private Coroutine musicFadeRoutine;
    private Coroutine ambientFadeRoutine;

    public AudioSource ActiveMusicSource { get; private set; }
    public MusicTrackConfigSO CurrentTrack { get; private set; }

    public event Action<AudioSource, MusicTrackConfigSO> OnActiveMusicChanged;
    public event Action<MusicTrackConfigSO> OnTrackMetadataUpdated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureOnLoad() => EnsureExists();

    public static AudioManager EnsureExists()
    {
        if (Instance != null) return Instance;

        AudioManager existing = FindFirstObjectByType<AudioManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab != null)
        {
            Instance = Instantiate(prefab);
            Instance.name = "AudioManager";
        }
        else
        {
            var go = new GameObject("AudioManager");
            Instance = go.AddComponent<AudioManager>();
        }
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            foreach (AudioSource src in GetComponentsInChildren<AudioSource>(true))
            {
                src.Stop();
                src.enabled = false;
            }
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeMixerAndSources();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        HookGameManager();
    }

    private void Start()
    {
        HookGameManager();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnhookGameManager();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnhookGameManager();
        if (Instance == this) Instance = null;
    }

    private void InitializeMixerAndSources()
    {
        if (audioMixer != null)
        {
            if (musicGroup == null)
            {
                var groups = audioMixer.FindMatchingGroups("Music");
                if (groups != null && groups.Length > 0) musicGroup = groups[0];
            }
            if (sfxGroup == null)
            {
                var groups = audioMixer.FindMatchingGroups("SFX");
                if (groups != null && groups.Length > 0) sfxGroup = groups[0];
            }
            if (ambientGroup == null)
            {
                var groups = audioMixer.FindMatchingGroups("Ambient");
                if (groups != null && groups.Length > 0) ambientGroup = groups[0];
            }
        }
        if (ambientGroup == null) ambientGroup = sfxGroup;

        musicSourceA = GetComponent<AudioSource>();
        if (musicSourceA == null) musicSourceA = gameObject.AddComponent<AudioSource>();
        musicSourceA.playOnAwake = false;
        musicSourceA.loop = true;
        musicSourceA.spatialBlend = 0f;
        musicSourceA.ignoreListenerPause = true;
        if (musicGroup != null) musicSourceA.outputAudioMixerGroup = musicGroup;

        musicSourceB = CreateChildSource("MusicSourceB", musicGroup, loop: true, ignoreListenerPause: true);
        ActiveMusicSource = musicSourceA;

        sfxSources = new AudioSource[SfxPoolSize];
        for (int i = 0; i < SfxPoolSize; i++)
            sfxSources[i] = CreateChildSource($"SfxSource_{i}", sfxGroup, loop: false, ignoreListenerPause: false);

        ambientBedSource = CreateChildSource("AmbientBedSource", ambientGroup, loop: true, ignoreListenerPause: false);
        ambientBedSource.volume = DefaultAmbientBedVolume;

        ambientOneShotSource = CreateChildSource("AmbientOneShotSource", ambientGroup, loop: false, ignoreListenerPause: false);
    }

    private AudioSource CreateChildSource(string childName, AudioMixerGroup group, bool loop, bool ignoreListenerPause)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = ignoreListenerPause;
        if (group != null) src.outputAudioMixerGroup = group;
        return src;
    }

    public void ConfigureDefaults(AudioMixer mixer, AudioClip[] footsteps)
    {
        if (mixer != null)
        {
            audioMixer = mixer;
            musicGroup = null;
            sfxGroup = null;
            ambientGroup = null;
            InitializeMixerGroups();
        }
        if (footsteps != null && footsteps.Length > 0)
            footstepClips = footsteps;
    }

    private void InitializeMixerGroups()
    {
        if (audioMixer == null) return;
        var m = audioMixer.FindMatchingGroups("Music");
        if (m != null && m.Length > 0) musicGroup = m[0];
        var s = audioMixer.FindMatchingGroups("SFX");
        if (s != null && s.Length > 0) sfxGroup = s[0];
        var a = audioMixer.FindMatchingGroups("Ambient");
        if (a != null && a.Length > 0) ambientGroup = a[0];
        if (ambientGroup == null) ambientGroup = sfxGroup;

        if (musicSourceA != null && musicGroup != null) musicSourceA.outputAudioMixerGroup = musicGroup;
        if (musicSourceB != null && musicGroup != null) musicSourceB.outputAudioMixerGroup = musicGroup;
        if (sfxSources != null && sfxGroup != null)
        {
            foreach (var src in sfxSources)
                if (src != null) src.outputAudioMixerGroup = sfxGroup;
        }
        if (ambientBedSource != null && ambientGroup != null) ambientBedSource.outputAudioMixerGroup = ambientGroup;
        if (ambientOneShotSource != null && ambientGroup != null) ambientOneShotSource.outputAudioMixerGroup = ambientGroup;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HookGameManager();
        if (scene.name == SceneLoader.SceneEnum.MainMenu.ToString())
        {
            StopAmbience(0f);
            isPaused = false;
            SetActiveMusicVolume(1f);
        }
    }

    private void HookGameManager()
    {
        if (GameManager.Instance == null)
        {
            hookedGameManager = false;
            return;
        }
        if (hookedGameManager) return;
        GameManager.Instance.onGamePause -= OnGamePaused;
        GameManager.Instance.onGamePause += OnGamePaused;
        GameManager.Instance.onGameUnPause -= OnGameUnpaused;
        GameManager.Instance.onGameUnPause += OnGameUnpaused;
        hookedGameManager = true;
    }

    private void UnhookGameManager()
    {
        if (!hookedGameManager || GameManager.Instance == null) return;
        GameManager.Instance.onGamePause -= OnGamePaused;
        GameManager.Instance.onGameUnPause -= OnGameUnpaused;
        hookedGameManager = false;
    }

    private void OnGamePaused()
    {
        isPaused = true;
        if (ambientBedSource != null && ambientBedSource.isPlaying) ambientBedSource.Pause();
        if (ambientOneShotSource != null && ambientOneShotSource.isPlaying) ambientOneShotSource.Pause();
        SetActiveMusicVolume(0.4f);
    }

    private void OnGameUnpaused()
    {
        isPaused = false;
        if (ambientBedSource != null) ambientBedSource.UnPause();
        if (ambientOneShotSource != null) ambientOneShotSource.UnPause();
        SetActiveMusicVolume(1f);
    }

    public void EnterMenuAudio(MusicTrackConfigSO menuTrack)
    {
        StopAmbience(0f);
        isPaused = false;
        SetActiveMusicVolume(1f);
        if (menuTrack == null || menuTrack.clip == null) return;
        if (ActiveMusicSource == null || ActiveMusicSource.clip != menuTrack.clip || !ActiveMusicSource.isPlaying)
            CrossfadeMusic(menuTrack, 0.8f);
        else
            CrossfadeMusic(menuTrack, 0f);
    }

    public void CrossfadeMusic(MusicTrackConfigSO track, float fadeSeconds = 1f)
    {
        if (track == null || track.clip == null) return;

        if (ActiveMusicSource != null && ActiveMusicSource.clip == track.clip && ActiveMusicSource.isPlaying)
        {
            SetActiveMusicVolume(track.defaultVolume);
            CurrentTrack = track;
            OnTrackMetadataUpdated?.Invoke(track);
            return;
        }

        if (musicFadeRoutine != null) StopCoroutine(musicFadeRoutine);
        if (fadeSeconds <= 0.01f)
        {
            AudioSource target = ActiveMusicSource != null ? ActiveMusicSource : musicSourceA;
            AudioSource other = target == musicSourceA ? musicSourceB : musicSourceA;
            if (other != null) other.Stop();
            target.clip = track.clip;
            target.volume = track.defaultVolume;
            target.loop = true;
            target.Play();
            ActiveMusicSource = target;
            CurrentTrack = track;
            OnActiveMusicChanged?.Invoke(ActiveMusicSource, track);
            return;
        }

        musicFadeRoutine = StartCoroutine(CrossfadeRoutine(track, fadeSeconds));
    }

    private IEnumerator CrossfadeRoutine(MusicTrackConfigSO track, float fadeSeconds)
    {
        AudioSource outgoing = ActiveMusicSource != null ? ActiveMusicSource : musicSourceA;
        AudioSource incoming = outgoing == musicSourceA ? musicSourceB : musicSourceA;

        incoming.clip = track.clip;
        incoming.loop = true;
        incoming.volume = 0f;
        incoming.Play();

        ActiveMusicSource = incoming;
        CurrentTrack = track;
        OnActiveMusicChanged?.Invoke(ActiveMusicSource, track);

        float startOutVol = outgoing.isPlaying ? outgoing.volume : 0f;
        float targetVol = track.defaultVolume;
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeSeconds);
            incoming.volume = Mathf.Lerp(0f, targetVol, t);
            if (outgoing.isPlaying) outgoing.volume = Mathf.Lerp(startOutVol, 0f, t);
            yield return null;
        }

        incoming.volume = targetVol;
        if (outgoing.isPlaying)
        {
            outgoing.Stop();
            outgoing.volume = 0f;
        }
        musicFadeRoutine = null;
    }

    public void SetActiveMusicVolume(float volume)
    {
        if (ActiveMusicSource != null)
            ActiveMusicSource.volume = Mathf.Clamp01(volume);
    }

    public void PlaySfx(AudioClip clip, float volume = 1f, float minPitch = 1f, float maxPitch = 1f,
        float panStereo = 0f, bool ignoreListenerPause = false)
    {
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;

        AudioSource src = sfxSources[sfxIndex % sfxSources.Length];
        sfxIndex = (sfxIndex + 1) % sfxSources.Length;
        src.pitch = Mathf.Approximately(minPitch, maxPitch) ? minPitch : UnityEngine.Random.Range(minPitch, maxPitch);
        src.panStereo = Mathf.Clamp(panStereo, -1f, 1f);
        src.ignoreListenerPause = ignoreListenerPause;
        src.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void PlayFootstep(float volumeScale = 1f)
    {
        if (footstepClips == null || footstepClips.Length == 0) return;
        AudioClip clip = footstepClips[UnityEngine.Random.Range(0, footstepClips.Length)];
        PlaySfx(clip, 0.28f * volumeScale, 0.92f, 1.08f);
    }

    public void StartAmbienceBed(AudioClip clip, float volume = DefaultAmbientBedVolume)
    {
        if (ambientFadeRoutine != null)
        {
            StopCoroutine(ambientFadeRoutine);
            ambientFadeRoutine = null;
        }
        if (ambientBedSource == null) return;
        if (clip == null)
        {
            ambientBedSource.Stop();
            return;
        }
        ambientBedSource.clip = clip;
        ambientBedSource.loop = true;
        ambientBedSource.volume = Mathf.Clamp01(volume);
        SetAmbientDuck(false);
        if (!ambientBedSource.isPlaying) ambientBedSource.Play();
        if (isPaused) ambientBedSource.Pause();
    }

    public void PlayAmbientOneShot(AudioClip clip, float volume, float minPitch, float maxPitch, float panStereo)
    {
        if (clip == null || ambientOneShotSource == null || isPaused) return;
        ambientOneShotSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
        ambientOneShotSource.panStereo = Mathf.Clamp(panStereo, -1f, 1f);
        ambientOneShotSource.volume = 1f;
        ambientOneShotSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void StopAmbience(float fadeSeconds = 0f)
    {
        if (ambientFadeRoutine != null)
        {
            StopCoroutine(ambientFadeRoutine);
            ambientFadeRoutine = null;
        }

        if (fadeSeconds <= 0f)
        {
            if (ambientBedSource != null)
            {
                ambientBedSource.Stop();
                ambientBedSource.volume = DefaultAmbientBedVolume;
            }
            if (ambientOneShotSource != null)
            {
                ambientOneShotSource.Stop();
                ambientOneShotSource.volume = 1f;
            }
            SetAmbientDuck(false);
            return;
        }

        ambientFadeRoutine = StartCoroutine(FadeOutAmbienceRoutine(fadeSeconds));
    }

    private IEnumerator FadeOutAmbienceRoutine(float fadeSeconds)
    {
        float startBed = ambientBedSource != null ? ambientBedSource.volume : 0f;
        float startShot = ambientOneShotSource != null ? ambientOneShotSource.volume : 0f;
        if (ambientBedSource != null) ambientBedSource.UnPause();
        if (ambientOneShotSource != null) ambientOneShotSource.UnPause();

        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeSeconds);
            if (ambientBedSource != null) ambientBedSource.volume = Mathf.Lerp(startBed, 0f, t);
            if (ambientOneShotSource != null) ambientOneShotSource.volume = Mathf.Lerp(startShot, 0f, t);
            yield return null;
        }

        if (ambientBedSource != null)
        {
            ambientBedSource.Stop();
            ambientBedSource.volume = DefaultAmbientBedVolume;
        }
        if (ambientOneShotSource != null)
        {
            ambientOneShotSource.Stop();
            ambientOneShotSource.volume = 1f;
        }
        SetAmbientDuck(false);
        ambientFadeRoutine = null;
    }

    public void SetAmbientDuck(bool ducked)
    {
        if (audioMixer != null)
            audioMixer.SetFloat("AmbientDuckVolume", ducked ? -6f : 0f);
    }
}
