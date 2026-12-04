using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Creates and wires all Rush-hour, Audio, and VFX ScriptableObjects, Prefabs, and Scenes cleanly.
/// Run via <c>Tools/Dish Rushing/Setup Rush Hour &amp; VFX Production</c>.
/// </summary>
public static class RushHourProductionSetup
{
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string MixerPath = "Assets/NewAudioMixer.mixer";

    [MenuItem("Tools/Dish Rushing/Setup Rush Hour & VFX Production")]
    public static void BuildAll()
    {
        EnsureFolder("Assets/Scriptable_Objects/Audio");
        EnsureFolder("Assets/Scriptable_Objects/Levels");
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Prefabs/VFX");
        EnsureFolder("Assets/Materials");

        ConfigureVfxTextureImports();
        ConfigureAudioImports();
        AssetDatabase.Refresh();

        Material particleMat = EnsureParticleMaterial();

        MusicTrackConfigSO trackRegular = CreateOrUpdateTrack(
            "Assets/Scriptable_Objects/Audio/Track_Regular.asset",
            "Assets/Sounds/culinary-swing_93943.mp3", 122f, 4, 0.2345f, 1f);

        MusicTrackConfigSO trackRushHour = CreateOrUpdateTrack(
            "Assets/Scriptable_Objects/Audio/Track_RushHour.asset",
            "Assets/Sounds/Music/bgm_rush_hour_eatery.ogg", 128f, 4, 0f, 1f);

        LevelConfigSO regularLevel = CreateOrUpdateRegularLevel(trackRegular);
        LevelConfigSO rushLevel = CreateOrUpdateRushHourLevel(trackRushHour);

        LevelCatalogSO catalog = CreateOrUpdateCatalog(regularLevel, rushLevel);
        Debug.Assert(catalog != null);

        BuildAudioManagerPrefab();
        GameObject footstepPrefab = BuildFootstepPrefab(particleMat);
        GameObject sweatPrefab = BuildSweatPrefab(particleMat);

        UpdateDishWashingUIPrefab();
        GameOverPrefabBuilder.Build();
        FixSettingsPanelPrefab();

        WireGamePlayScene(footstepPrefab, sweatPrefab);
        WireMainMenuScene(trackRegular);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("DishRushing Rush-hour, Audio, and VFX Production Setup completed.");
    }

    private static void ConfigureVfxTextureImports()
    {
        string[] paths =
        {
            "Assets/Textures/VFX/vfx_soap_bubble.png",
            "Assets/Textures/VFX/vfx_water_drop.png",
            "Assets/Textures/VFX/vfx_dust_puff.png",
            "Assets/Textures/VFX/vfx_sparkle_star.png",
            "Assets/Textures/VFX/vfx_sweat_drop.png"
        };
        foreach (string path in paths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = path.Contains("dust") || path.Contains("sweat") ? 16f : 32f;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    private static void ConfigureAudioImports()
    {
        ConfigureAudioFile("Assets/Sounds/culinary-swing_93943.mp3", false, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.7f);
        ConfigureAudioFile("Assets/Sounds/Music/bgm_rush_hour_eatery.ogg", false, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.7f);
        ConfigureAudioFile("Assets/Sounds/Ambient/amb_rush_eatery_bed.ogg", false, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.6f);

        for (int i = 1; i <= 5; i++)
        {
            ConfigureAudioFile($"Assets/Sounds/Ambient/sfx_amb_clatter_{i:00}.wav", true, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.65f);
            ConfigureAudioFile($"Assets/Sounds/Ambient/sfx_amb_order_call_{i:00}.wav", true, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.65f);
        }

        for (int i = 1; i <= 4; i++)
            ConfigureAudioFile($"Assets/Sounds/SFX/sfx_footstep_{i:00}.wav", true, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.PCM, 1f);

        ConfigureAudioFile("Assets/Sounds/SFX/sfx_beat_splash_01.wav", true, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.PCM, 1f);
        ConfigureAudioFile("Assets/Sounds/SFX/sfx_beat_splash_02.wav", true, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.PCM, 1f);
        ConfigureAudioFile("Assets/Sounds/SFX/sfx_perfect_rinse.wav", true, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.PCM, 1f);
        ConfigureAudioFile("Assets/Sounds/SFX/sfx_scrub_foam_loop.wav", true, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, 1f);
        ConfigureAudioFile("Assets/Sounds/SFX/sfx_rush_bell.wav", true, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, 1f);
    }

    private static void ConfigureAudioFile(string path, bool mono, AudioClipLoadType loadType, AudioCompressionFormat format, float quality)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) return;
        importer.forceToMono = mono;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = loadType;
        settings.compressionFormat = format;
        settings.quality = quality;
        settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
        settings.sampleRateOverride = 44100;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    private static Material EnsureParticleMaterial()
    {
        const string matPath = "Assets/Materials/VFX_Particles_Unlit.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }

    private static MusicTrackConfigSO CreateOrUpdateTrack(string assetPath, string clipPath, float bpm, int beatsPerBar, float firstBeatOffsetSec, float defaultVol)
    {
        var asset = AssetDatabase.LoadAssetAtPath<MusicTrackConfigSO>(assetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<MusicTrackConfigSO>();
            AssetDatabase.CreateAsset(asset, assetPath);
        }
        asset.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        asset.bpm = bpm;
        asset.beatsPerBar = beatsPerBar;
        asset.firstBeatOffsetSec = firstBeatOffsetSec;
        asset.defaultVolume = defaultVol;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static LevelConfigSO CreateOrUpdateRegularLevel(MusicTrackConfigSO track)
    {
        const string path = "Assets/Scriptable_Objects/Levels/Level_Regular.asset";
        var level = LoadOrCreate<LevelConfigSO>(path);
        var b1 = AssetDatabase.LoadAssetAtPath<BowlSO>("Assets/Scriptable_Objects/Bowl_1.asset");
        var b2 = AssetDatabase.LoadAssetAtPath<BowlSO>("Assets/Scriptable_Objects/Bowl_2.asset");

        level.levelId = "regular";
        level.displayName = "Ca Thường";
        level.mode = ShiftMode.Regular;
        level.durationSeconds = 120f;
        level.useRushTimerSkin = false;
        level.timerBadgeText = string.Empty;
        level.shiftEndsOnQuota = true;
        level.requiredCleanBowls = 10;
        level.targetWinMoney = 0;
        level.twoStarMoney = 130;
        level.threeStarMoney = 180;
        level.allowedMistakes = 3;
        level.infiniteSpawn = false;
        level.finiteSpawnCount = 10;
        level.initialSpawnInterval = 2f;
        level.minSpawnInterval = 2f;
        level.maxActiveDirtyStacks = 12;
        level.bowlWeights = new[]
        {
            new WeightedBowlEntry { bowl = b1, weight = 0.5f },
            new WeightedBowlEntry { bowl = b2, weight = 0.5f }
        };
        level.customerSpawnInterval = 5f;
        level.customerBehavior = new CustomerBehaviorConfig
        {
            walkSpeed = 2f,
            idleChance = 0.35f,
            idleSeconds = new Vector2(1f, 3f),
            seatedSeconds = new Vector2(8f, 18f),
            stayUntilEndChance = 0.25f
        };
        level.ownerGlobalCooldown = 6f;
        level.ownerPerKindCooldown = 15f;
        level.ownerPileUpThreshold = 12;
        level.ownerTimeLowSeconds = 20f;
        level.chefOfferAtSeconds = new[] { 20f, 70f, 120f };
        level.chefStaminaRecovery = 40f;
        level.enableRushWaveEvents = false;
        level.skipTutorial = false;
        level.bgmTrack = track;
        level.ambientBedClip = null;
        level.enableRushAmbience = false;

        EditorUtility.SetDirty(level);
        return level;
    }

    private static LevelConfigSO CreateOrUpdateRushHourLevel(MusicTrackConfigSO track)
    {
        const string path = "Assets/Scriptable_Objects/Levels/Level_RushHour.asset";
        var level = LoadOrCreate<LevelConfigSO>(path);
        var b1 = AssetDatabase.LoadAssetAtPath<BowlSO>("Assets/Scriptable_Objects/Bowl_1.asset");
        var b2 = AssetDatabase.LoadAssetAtPath<BowlSO>("Assets/Scriptable_Objects/Bowl_2.asset");
        var b3 = AssetDatabase.LoadAssetAtPath<BowlSO>("Assets/Scriptable_Objects/Bowl_3.asset");
        var b4 = AssetDatabase.LoadAssetAtPath<BowlSO>("Assets/Scriptable_Objects/Bowl_4.asset");

        level.levelId = "rush_hour";
        level.displayName = "Giờ Cao Điểm";
        level.mode = ShiftMode.RushHour;
        level.durationSeconds = 150f;
        level.useRushTimerSkin = true;
        level.timerBadgeText = "GIỜ CAO ĐIỂM";
        level.shiftEndsOnQuota = false;
        level.requiredCleanBowls = 0;
        level.targetWinMoney = 80;
        level.twoStarMoney = 130;
        level.threeStarMoney = 180;
        level.allowedMistakes = 5;
        level.infiniteSpawn = true;
        level.finiteSpawnCount = 0;
        level.initialSpawnInterval = 1.2f;
        level.minSpawnInterval = 0.7f;
        level.maxActiveDirtyStacks = 11;
        level.bowlWeights = new[]
        {
            new WeightedBowlEntry { bowl = b1, weight = 0.10f },
            new WeightedBowlEntry { bowl = b2, weight = 0.30f },
            new WeightedBowlEntry { bowl = b3, weight = 0.35f },
            new WeightedBowlEntry { bowl = b4, weight = 0.25f }
        };
        level.customerSpawnInterval = 1.6f;
        level.customerBehavior = new CustomerBehaviorConfig
        {
            walkSpeed = 2.6f,
            idleChance = 0.15f,
            idleSeconds = new Vector2(0.5f, 1.2f),
            seatedSeconds = new Vector2(4f, 9f),
            stayUntilEndChance = 0.05f
        };
        level.ownerGlobalCooldown = 3.5f;
        level.ownerPerKindCooldown = 8f;
        level.ownerPileUpThreshold = 8;
        level.ownerTimeLowSeconds = 30f;
        level.chefOfferAtSeconds = new[] { 15f, 45f, 75f, 105f, 135f };
        level.chefStaminaRecovery = 45f;
        level.enableRushWaveEvents = true;
        level.skipTutorial = true;
        level.bgmTrack = track;
        level.ambientBedClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Ambient/amb_rush_eatery_bed.ogg");
        level.enableRushAmbience = true;

        EditorUtility.SetDirty(level);
        return level;
    }

    private static LevelCatalogSO CreateOrUpdateCatalog(LevelConfigSO regular, LevelConfigSO rushHour)
    {
        const string path = "Assets/Resources/LevelCatalog.asset";
        var catalog = LoadOrCreate<LevelCatalogSO>(path);
        var hell = AssetDatabase.LoadAssetAtPath<LevelConfigSO>("Assets/Scriptable_Objects/Levels/Level_Hell.asset");
        catalog.levels = hell != null ? new[] { regular, rushHour, hell } : new[] { regular, rushHour };
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    private static void BuildAudioManagerPrefab()
    {
        const string path = "Assets/Resources/AudioManager.prefab";
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        var footsteps = new[]
        {
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/footstep_wood_single.wav"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_01.wav"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_02.wav"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_03.wav"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_04.wav")
        };

        var go = new GameObject("AudioManager", typeof(AudioManager), typeof(AudioSource));
        var mgr = go.GetComponent<AudioManager>();
        mgr.ConfigureDefaults(mixer, footsteps);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    private static GameObject BuildFootstepPrefab(Material baseMat)
    {
        const string path = "Assets/Prefabs/VFX/FootstepDustVfx.prefab";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/VFX/vfx_dust_puff.png");
        Material mat = EnsureTexturedParticleMaterial("Assets/Materials/VFX_Dust_Mat.mat", baseMat, tex);

        var go = new GameObject("FootstepDustVfx", typeof(SortingGroup), typeof(ParticleSystem));
        var sg = go.GetComponent<SortingGroup>();
        sg.sortingLayerName = "Ground";
        sg.sortingOrder = 1;
        sg.sortAtRoot = true;

        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.38f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
        main.maxParticles = 48;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.04f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.y = new ParticleSystem.MinMaxCurve(0.18f);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.75f), new Keyframe(0.3f, 1.15f), new Keyframe(1f, 0f)));

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.60f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = grad;

        var psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sortingLayerName = "Ground";
        psr.sortingOrder = 1;
        psr.sharedMaterial = mat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject BuildSweatPrefab(Material baseMat)
    {
        const string path = "Assets/Prefabs/VFX/LowStaminaSweatVfx.prefab";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/VFX/vfx_sweat_drop.png");
        Material mat = EnsureTexturedParticleMaterial("Assets/Materials/VFX_Sweat_Mat.mat", baseMat, tex);

        var go = new GameObject("LowStaminaSweatVfx", typeof(ParticleSystem));
        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.8f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 0.35f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
        main.startSize = 0.14f;
        main.startColor = (Color)new Color32(139, 233, 253, 255);
        main.gravityModifier = 0.6f;
        main.maxParticles = 12;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.1f;

        var psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sortingLayerName = "Player";
        psr.sortingOrder = 2;
        psr.sharedMaterial = mat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void UpdateDishWashingUIPrefab()
    {
        const string path = "Assets/Resources/DishWashingUI.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view = root.GetComponent<DishWashingView>();
            var beatClock = root.GetComponent<MusicBeatClock>() ?? root.AddComponent<MusicBeatClock>();

            Transform screen = root.transform.Find("Screen");
            Transform dirt = screen != null ? screen.Find("Dirt") : null;
            if (dirt == null)
            {
                Debug.LogWarning("Could not find Screen/Dirt in DishWashingUI.prefab");
                return;
            }

            Transform existingVfx = dirt.Find("VfxLayer");
            if (existingVfx != null) Object.DestroyImmediate(existingVfx.gameObject);

            var vfxLayerGo = new GameObject("VfxLayer", typeof(RectTransform), typeof(DishWashingVfxController));
            var vfxLayerRect = vfxLayerGo.GetComponent<RectTransform>();
            vfxLayerRect.SetParent(dirt, false);
            vfxLayerRect.anchorMin = Vector2.zero;
            vfxLayerRect.anchorMax = Vector2.one;
            vfxLayerRect.pivot = new Vector2(0.5f, 0.5f);
            vfxLayerRect.anchoredPosition = Vector2.zero;
            vfxLayerRect.sizeDelta = Vector2.zero;

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Texture bubbleTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/VFX/vfx_soap_bubble.png");
            Texture dustTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/VFX/vfx_dust_puff.png");
            Texture dropTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/VFX/vfx_water_drop.png");
            Texture starTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/VFX/vfx_sparkle_star.png");

            UIParticleSystem soap = CreateUiPs(vfxLayerRect, "SoapFoamVfx", bubbleTex, 90,
                new ParticleSystem.MinMaxCurve(0.35f, 0.65f), new ParticleSystem.MinMaxCurve(28f, 65f),
                new ParticleSystem.MinMaxCurve(10f, 22f), -0.12f, 16f, false,
                new Color32(255, 255, 255, 230), new Color32(217, 247, 255, 217));

            UIParticleSystem dryDust = CreateUiPs(vfxLayerRect, "DryDustVfx", dustTex, 30,
                new ParticleSystem.MinMaxCurve(0.25f, 0.40f), new ParticleSystem.MinMaxCurve(18f, 40f),
                new ParticleSystem.MinMaxCurve(6f, 12f), 0.20f, 12f, false,
                new Color32(166, 124, 82, 166), new Color32(122, 86, 53, 140));

            UIParticleSystem beatSplash = CreateUiPs(vfxLayerRect, "BeatSplashVfx", dropTex, 64,
                new ParticleSystem.MinMaxCurve(0.28f, 0.48f), new ParticleSystem.MinMaxCurve(140f, 280f),
                new ParticleSystem.MinMaxCurve(8f, 18f), 1.15f, 10f, false,
                new Color32(255, 255, 255, 255), new Color32(124, 232, 255, 242));

            UIParticleSystem perfectRinse = CreateUiPs(vfxLayerRect, "PerfectRinseVfx", starTex, 40,
                new ParticleSystem.MinMaxCurve(0.45f, 0.75f), new ParticleSystem.MinMaxCurve(110f, 220f),
                new ParticleSystem.MinMaxCurve(12f, 24f), 0.35f, 96f, true,
                new Color32(255, 255, 255, 255), new Color32(141, 242, 255, 255));

            var ringGo = new GameObject("BeatRingFeedback", typeof(RectTransform), typeof(Image));
            var ringRect = ringGo.GetComponent<RectTransform>();
            ringRect.SetParent(vfxLayerRect, false);
            ringRect.sizeDelta = new Vector2(44f, 44f);
            var ringImg = ringGo.GetComponent<Image>();
            ringImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/VFX/vfx_soap_bubble.png");
            ringImg.color = new Color32(124, 232, 255, 230);
            ringImg.raycastTarget = false;
            ringGo.SetActive(false);

            var popupGo = new GameObject("BeatPopupLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            var popupRect = popupGo.GetComponent<RectTransform>();
            popupRect.SetParent(vfxLayerRect, false);
            popupRect.sizeDelta = new Vector2(180f, 36f);
            var popupTmp = popupGo.GetComponent<TextMeshProUGUI>();
            popupTmp.font = font;
            popupTmp.fontSize = 22f;
            popupTmp.fontStyle = FontStyles.Bold;
            popupTmp.alignment = TextAlignmentOptions.Center;
            popupTmp.color = new Color32(46, 196, 182, 255);
            popupTmp.raycastTarget = false;
            popupGo.SetActive(false);

            var vfxController = vfxLayerGo.GetComponent<DishWashingVfxController>();
            var vfxSo = new SerializedObject(vfxController);
            vfxSo.FindProperty("soapFoamVfx").objectReferenceValue = soap;
            vfxSo.FindProperty("dryDustVfx").objectReferenceValue = dryDust;
            vfxSo.FindProperty("beatSplashVfx").objectReferenceValue = beatSplash;
            vfxSo.FindProperty("perfectRinseVfx").objectReferenceValue = perfectRinse;
            vfxSo.FindProperty("beatRingFeedback").objectReferenceValue = ringImg;
            vfxSo.FindProperty("beatPopupLabel").objectReferenceValue = popupTmp;
            var splashArr = vfxSo.FindProperty("beatSplashClips");
            splashArr.arraySize = 2;
            splashArr.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_beat_splash_01.wav");
            splashArr.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_beat_splash_02.wav");
            vfxSo.FindProperty("perfectRinseClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_perfect_rinse.wav");
            vfxSo.FindProperty("scrubFoamLoopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_scrub_foam_loop.wav");
            vfxSo.ApplyModifiedPropertiesWithoutUndo();

            if (view != null)
            {
                var viewSo = new SerializedObject(view);
                viewSo.FindProperty("vfxController").objectReferenceValue = vfxController;
                viewSo.FindProperty("beatClock").objectReferenceValue = beatClock;
                viewSo.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static UIParticleSystem CreateUiPs(RectTransform parent, string name, Texture tex, int maxParticles,
        ParticleSystem.MinMaxCurve life, ParticleSystem.MinMaxCurve speed, ParticleSystem.MinMaxCurve size,
        float gravity, float radius, bool emitFromEdge, Color32 colorA, Color32 colorB)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(ParticleSystem), typeof(UIParticleSystem));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient((Color)colorA, (Color)colorB);
        main.gravityModifier = gravity;
        main.maxParticles = maxParticles;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.radiusThickness = emitFromEdge ? 0f : 1f;

        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.7f), new Keyframe(0.25f, 1.15f), new Keyframe(1f, 0f)));

        if (go.TryGetComponent<ParticleSystemRenderer>(out var psr))
            psr.enabled = false;

        var uiPs = go.GetComponent<UIParticleSystem>();
        uiPs.ConfigureTexture(tex);
        return uiPs;
    }

    private static void FixSettingsPanelPrefab()
    {
        const string path = "Assets/Prefabs/SettingsPanel.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            FixSettingsSlidersInHierarchy(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void FixSettingsSlidersInHierarchy(GameObject root)
    {
        foreach (var ctrl in root.GetComponentsInChildren<SettingsMenuController>(true))
        {
            if (ctrl.musicSlider != null)
            {
                ctrl.musicSlider.minValue = 0f;
                ctrl.musicSlider.maxValue = 1f;
                while (ctrl.musicSlider.onValueChanged.GetPersistentEventCount() > 0)
                    UnityEventTools.RemovePersistentListener(ctrl.musicSlider.onValueChanged, 0);
                UnityEventTools.AddPersistentListener(ctrl.musicSlider.onValueChanged, ctrl.UpdateMusic);
            }
            if (ctrl.sfxSlider != null)
            {
                ctrl.sfxSlider.minValue = 0f;
                ctrl.sfxSlider.maxValue = 1f;
                while (ctrl.sfxSlider.onValueChanged.GetPersistentEventCount() > 0)
                    UnityEventTools.RemovePersistentListener(ctrl.sfxSlider.onValueChanged, 0);
                UnityEventTools.AddPersistentListener(ctrl.sfxSlider.onValueChanged, ctrl.UpdateSFX);
            }
        }
    }

    private static void WireGamePlayScene(GameObject footstepPrefab, GameObject sweatPrefab)
    {
        const string scenePath = "Assets/Scenes/GamePlay.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        foreach (var root in scene.GetRootGameObjects())
            FixSettingsSlidersInHierarchy(root);

        var ambienceGo = GameObject.Find("RushHourAmbienceController") ?? new GameObject("RushHourAmbienceController");
        var ambienceCtrl = ambienceGo.GetComponent<RushHourAmbienceController>() ?? ambienceGo.AddComponent<RushHourAmbienceController>();
        var ambSo = new SerializedObject(ambienceCtrl);
        var clatterArr = ambSo.FindProperty("clatterClips");
        clatterArr.arraySize = 5;
        var orderArr = ambSo.FindProperty("orderCallClips");
        orderArr.arraySize = 5;
        for (int i = 0; i < 5; i++)
        {
            clatterArr.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/Ambient/sfx_amb_clatter_{i + 1:00}.wav");
            orderArr.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/Ambient/sfx_amb_order_call_{i + 1:00}.wav");
        }
        ambSo.ApplyModifiedPropertiesWithoutUndo();

        var directorGo = GameObject.Find("RushHourEventDirector") ?? new GameObject("RushHourEventDirector");
        var director = directorGo.GetComponent<RushHourEventDirector>() ?? directorGo.AddComponent<RushHourEventDirector>();
        var dirSo = new SerializedObject(director);
        dirSo.FindProperty("rushBellClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_rush_bell.wav");
        dirSo.FindProperty("ambienceController").objectReferenceValue = ambienceCtrl;
        dirSo.ApplyModifiedPropertiesWithoutUndo();

        var bootGo = GameObject.Find("LevelBootstrapper") ?? new GameObject("LevelBootstrapper");
        var boot = bootGo.GetComponent<LevelBootstrapper>() ?? bootGo.AddComponent<LevelBootstrapper>();
        var bootSo = new SerializedObject(boot);
        bootSo.FindProperty("rushHourDirector").objectReferenceValue = director;
        bootSo.FindProperty("rushAmbienceController").objectReferenceValue = ambienceCtrl;
        bootSo.ApplyModifiedPropertiesWithoutUndo();

        Player player = Object.FindFirstObjectByType<Player>();
        if (player != null)
        {
            Transform dustTr = player.transform.Find("FootstepVfx");
            if (dustTr == null && footstepPrefab != null)
            {
                var dustObj = (GameObject)PrefabUtility.InstantiatePrefab(footstepPrefab, player.transform);
                dustObj.name = "FootstepVfx";
                dustTr = dustObj.transform;
                dustTr.localPosition = new Vector3(0f, -0.82f, 0f);
            }

            Transform sweatTr = player.transform.Find("LowStaminaSweatVfx");
            if (sweatTr == null && sweatPrefab != null)
            {
                var sweatObj = (GameObject)PrefabUtility.InstantiatePrefab(sweatPrefab, player.transform);
                sweatObj.name = "LowStaminaSweatVfx";
                sweatTr = sweatObj.transform;
                sweatTr.localPosition = new Vector3(0f, 0.55f, 0f);
            }

            var footstepVfx = player.GetComponent<PlayerFootstepVfx>() ?? player.gameObject.AddComponent<PlayerFootstepVfx>();
            var fvSo = new SerializedObject(footstepVfx);
            if (dustTr != null) fvSo.FindProperty("dustParticles").objectReferenceValue = dustTr.GetComponent<ParticleSystem>();
            if (sweatTr != null) fvSo.FindProperty("sweatParticles").objectReferenceValue = sweatTr.GetComponent<ParticleSystem>();
            fvSo.FindProperty("feetCollider").objectReferenceValue = player.GetComponent<CircleCollider2D>();
            fvSo.ApplyModifiedPropertiesWithoutUndo();
        }

        WireHudRushElements();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void WireHudRushElements()
    {
        var countDown = Object.FindFirstObjectByType<CountDownTime>();
        var hudStats = Object.FindFirstObjectByType<HudStats>();
        GameObject panelObj = GameObject.Find("PlayerInfoPanel");
        if (panelObj == null) return;

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Transform panel = panelObj.transform;

        Transform badgeTr = panel.Find("RushHourBadge");
        TMP_Text badgeTxt = null;
        if (badgeTr == null)
        {
            var badgeGo = new GameObject("RushHourBadge", typeof(RectTransform), typeof(Image));
            var rect = badgeGo.GetComponent<RectTransform>();
            rect.SetParent(panel, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -2f);
            rect.sizeDelta = new Vector2(150f, 22f);
            badgeGo.GetComponent<Image>().color = new Color32(201, 42, 42, 240);

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var txtRect = txtGo.GetComponent<RectTransform>();
            txtRect.SetParent(rect, false);
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.sizeDelta = Vector2.zero;
            badgeTxt = txtGo.GetComponent<TextMeshProUGUI>();
            badgeTxt.font = font;
            badgeTxt.fontSize = 13f;
            badgeTxt.fontStyle = FontStyles.Bold;
            badgeTxt.alignment = TextAlignmentOptions.Center;
            badgeTxt.color = new Color32(255, 243, 209, 255);
            badgeTxt.text = "GIỜ CAO ĐIỂM";
            badgeTxt.raycastTarget = false;
            badgeGo.SetActive(false);
        }
        else
        {
            badgeTxt = badgeTr.GetComponentInChildren<TMP_Text>(true);
        }

        if (countDown != null && badgeTxt != null)
        {
            var cdSo = new SerializedObject(countDown);
            cdSo.FindProperty("rushHourBadge").objectReferenceValue = badgeTxt;
            cdSo.ApplyModifiedPropertiesWithoutUndo();
        }

        Transform bonusTr = panel.Find("RushBonusBanner");
        TMP_Text bonusTxt;
        if (bonusTr == null)
        {
            var bonusGo = new GameObject("RushBonusBanner", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = bonusGo.GetComponent<RectTransform>();
            rect.SetParent(panel, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -4f);
            rect.sizeDelta = new Vector2(220f, 24f);
            bonusTxt = bonusGo.GetComponent<TextMeshProUGUI>();
            bonusTxt.font = font;
            bonusTxt.fontSize = 15f;
            bonusTxt.fontStyle = FontStyles.Bold;
            bonusTxt.alignment = TextAlignmentOptions.Center;
            bonusTxt.color = new Color32(255, 212, 59, 255);
            bonusTxt.raycastTarget = false;
            bonusGo.SetActive(false);
        }
        else
        {
            bonusTxt = bonusTr.GetComponent<TMP_Text>();
        }

        if (hudStats != null && bonusTxt != null)
        {
            var hsSo = new SerializedObject(hudStats);
            hsSo.FindProperty("rushBonusBanner").objectReferenceValue = bonusTxt;
            hsSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireMainMenuScene(MusicTrackConfigSO menuTrack)
    {
        const string scenePath = "Assets/Scenes/MainMenu.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        foreach (var root in scene.GetRootGameObjects())
            FixSettingsSlidersInHierarchy(root);

        var menuCtrl = Object.FindFirstObjectByType<MainMenuController>();
        var sceneAudio = Object.FindFirstObjectByType<AudioManager>();
        if (sceneAudio != null)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var footsteps = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/footstep_wood_single.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_01.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_02.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_03.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/sfx_footstep_04.wav")
            };
            sceneAudio.ConfigureDefaults(mixer, footsteps);
            EditorUtility.SetDirty(sceneAudio);
        }
        if (menuCtrl != null)
        {
            GameObject playBtnGo = GameObject.Find("PlayButton");
            Button rushBtn = null;
            TMP_Text lockLabel = null;

            Transform canvasTr = playBtnGo != null ? playBtnGo.transform.parent : null;
            Transform existingRush = canvasTr != null ? canvasTr.Find("RushHourButton") : null;
            if (existingRush == null && playBtnGo != null)
            {
                GameObject rushGo = Object.Instantiate(playBtnGo, canvasTr);
                rushGo.name = "RushHourButton";
                var playRect = playBtnGo.GetComponent<RectTransform>();
                var rushRect = rushGo.GetComponent<RectTransform>();
                rushRect.anchoredPosition = playRect.anchoredPosition + new Vector2(240f, 0f);

                rushBtn = rushGo.GetComponent<Button>();
                while (rushBtn.onClick.GetPersistentEventCount() > 0)
                    UnityEventTools.RemovePersistentListener(rushBtn.onClick, 0);

                var btnText = rushGo.GetComponentInChildren<TMP_Text>(true);
                if (btnText != null)
                {
                    btnText.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                    btnText.text = "Giờ Cao Điểm";
                }

                var lockGo = new GameObject("RushHourLockLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                var lockRect = lockGo.GetComponent<RectTransform>();
                lockRect.SetParent(rushRect, false);
                lockRect.anchorMin = new Vector2(0f, 0f);
                lockRect.anchorMax = new Vector2(1f, 0f);
                lockRect.pivot = new Vector2(0.5f, 1f);
                lockRect.anchoredPosition = new Vector2(0f, -6f);
                lockRect.sizeDelta = new Vector2(0f, 24f);
                lockLabel = lockGo.GetComponent<TextMeshProUGUI>();
                lockLabel.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                lockLabel.fontSize = 15f;
                lockLabel.alignment = TextAlignmentOptions.Center;
                lockLabel.color = new Color32(255, 224, 130, 255);
                lockLabel.text = "Thắng Ca Thường để mở";
                lockLabel.raycastTarget = false;
            }
            else if (existingRush != null)
            {
                rushBtn = existingRush.GetComponent<Button>();
                Transform lt = existingRush.Find("RushHourLockLabel");
                if (lt != null) lockLabel = lt.GetComponent<TMP_Text>();
            }

            var mcSo = new SerializedObject(menuCtrl);
            mcSo.FindProperty("menuTrack").objectReferenceValue = menuTrack;
            if (rushBtn != null) mcSo.FindProperty("rushHourButton").objectReferenceValue = rushBtn;
            if (lockLabel != null) mcSo.FindProperty("rushHourLockLabel").objectReferenceValue = lockLabel;
            mcSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static Material EnsureTexturedParticleMaterial(string matPath, Material baseMat, Texture2D tex)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(baseMat);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
        }
        return asset;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
