using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds <c>Assets/Resources/GameOverUI.prefab</c> matching the PauseUI pixel-art visual style.
/// </summary>
public static class GameOverPrefabBuilder
{
    private const string PrefabPath = "Assets/Resources/GameOverUI.prefab";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string PanelSpritePath = "Assets/Textures/UI/Navigation/Panels/panel_menu_cream.png";
    private const string WinTitlePath = "Assets/Textures/UI/Navigation/Titles/title_shiftclear.png";
    private const string LoseTitlePath = "Assets/Textures/UI/Navigation/Titles/title_gameover.png";
    private const string ConfirmButtonPath = "Assets/Textures/UI/Navigation/Buttons/btn_nav_confirm_sheet.png";
    private const string PrimaryButtonPath = "Assets/Textures/UI/Navigation/Buttons/btn_nav_primary_sheet.png";
    private const string DangerButtonPath = "Assets/Textures/UI/Navigation/Buttons/btn_nav_danger_sheet.png";

    [MenuItem("Tools/Dish Rushing/Build GameOverUI Prefab")]
    public static void Build()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Sprite panelSprite = LoadPrimarySprite(PanelSpritePath);
        Sprite winTitleSprite = LoadPrimarySprite(WinTitlePath);
        Sprite loseTitleSprite = LoadPrimarySprite(LoseTitlePath);

        if (font == null) Debug.LogWarning($"Missing TMP font at {FontPath}");
        if (panelSprite == null) Debug.LogError($"Missing panel sprite at {PanelSpritePath}");
        if (winTitleSprite == null) Debug.LogWarning($"Missing win title sprite at {WinTitlePath}");
        if (loseTitleSprite == null) Debug.LogError($"Missing lose title sprite at {LoseTitlePath}");

        var root = new GameObject("GameOverUI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(GameOverView));

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Overlay root (stretches full screen, toggled active/inactive)
        RectTransform overlay = MakeRect("Overlay", root.transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var bgImage = overlay.gameObject.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.8117647f);

        // Fireworks layer behind panel
        RectTransform fireworks = MakeRect("Fireworks", overlay, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Cream pixel-art panel matching PauseUI
        RectTransform panel = MakeRect("Panel", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 668f));
        var panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.sprite = panelSprite;
        panelImage.type = Image.Type.Sliced;
        panelImage.color = Color.white;

        // Title image (SHIFT CLEAR / GAME OVER)
        RectTransform titleRect = MakeRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(440f, 110f));
        var titleImage = titleRect.gameObject.AddComponent<Image>();
        titleImage.sprite = loseTitleSprite != null ? loseTitleSprite : winTitleSprite;
        titleImage.preserveAspect = true;
        titleImage.raycastTarget = false;

        // Loss reason text
        TMP_Text reasonText = CreateText("ReasonText", panel, font, string.Empty, 20f,
            new Color32(177, 57, 43, 255), FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -146f), new Vector2(470f, 30f));

        // Stats container (2-column rows)
        RectTransform statsContainer = MakeRect("StatsContainer", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -184f), new Vector2(460f, 136f));
        var statsLayout = statsContainer.gameObject.AddComponent<VerticalLayoutGroup>();
        statsLayout.spacing = 8f;
        statsLayout.childAlignment = TextAnchor.UpperCenter;
        statsLayout.childControlWidth = true;
        statsLayout.childControlHeight = false;
        statsLayout.childForceExpandWidth = true;
        statsLayout.childForceExpandHeight = false;

        TMP_Text deliveredValue = CreateStatRow(statsContainer, "Row_Delivered", "Đã giao", "0/10", font);
        TMP_Text pendingValue = CreateStatRow(statsContainer, "Row_Pending", "Chờ giao", "0", font);
        TMP_Text mistakesValue = CreateStatRow(statsContainer, "Row_Mistakes", "Lỗi", "0/3 (hỏng 0, vỡ 0)", font);
        TMP_Text moneyValue = CreateStatRow(statsContainer, "Row_Money", "Tiền", "0", font);

        // Star rank / personal best banner
        TMP_Text rankText = CreateText("RankBanner", panel, font, string.Empty, 20f,
            new Color32(143, 75, 20, 255), FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -328f), new Vector2(460f, 28f));
        rankText.gameObject.SetActive(false);

        // Vertical buttons container matching PauseUI
        RectTransform buttonsContainer = MakeRect("ButtonsContainer", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -372f), new Vector2(300f, 216f));
        var buttonsLayout = buttonsContainer.gameObject.AddComponent<VerticalLayoutGroup>();
        buttonsLayout.spacing = 12f;
        buttonsLayout.childAlignment = TextAnchor.UpperCenter;
        buttonsLayout.childControlWidth = false;
        buttonsLayout.childControlHeight = false;
        buttonsLayout.childForceExpandWidth = false;
        buttonsLayout.childForceExpandHeight = false;

        Button retryBtn = CreateNavButton(buttonsContainer, "RetryButton", "Chơi lại", ConfirmButtonPath, font);
        Button nextLevelBtn = CreateNavButton(buttonsContainer, "NextLevelButton", "Màn tiếp", PrimaryButtonPath, font);
        Button mainMenuBtn = CreateNavButton(buttonsContainer, "MainMenuButton", "Về Menu", DangerButtonPath, font);

        // Next level notice at bottom
        TMP_Text noticeText = CreateText("NextLevelNotice", panel, font, "Chưa có màn tiếp theo.", 18f,
            new Color32(117, 64, 37, 255), FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -604f), new Vector2(470f, 28f));
        noticeText.gameObject.SetActive(false);

        overlay.gameObject.SetActive(false);

        // Wire serialized fields on GameOverView
        var view = root.GetComponent<GameOverView>();
        var so = new SerializedObject(view);
        so.FindProperty("overlayRoot").objectReferenceValue = overlay;
        so.FindProperty("fireworksLayer").objectReferenceValue = fireworks;
        so.FindProperty("titleImage").objectReferenceValue = titleImage;
        so.FindProperty("winTitleSprite").objectReferenceValue = winTitleSprite;
        so.FindProperty("loseTitleSprite").objectReferenceValue = loseTitleSprite;
        so.FindProperty("reasonText").objectReferenceValue = reasonText;
        so.FindProperty("deliveredValueText").objectReferenceValue = deliveredValue;
        so.FindProperty("pendingValueText").objectReferenceValue = pendingValue;
        so.FindProperty("mistakesValueText").objectReferenceValue = mistakesValue;
        so.FindProperty("moneyValueText").objectReferenceValue = moneyValue;
        so.FindProperty("rankText").objectReferenceValue = rankText;
        so.FindProperty("retryButton").objectReferenceValue = retryBtn;
        so.FindProperty("nextLevelButton").objectReferenceValue = nextLevelBtn;
        so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
        so.FindProperty("nextLevelNotice").objectReferenceValue = noticeText;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Built {PrefabPath} successfully.");
    }

    private static TMP_Text CreateStatRow(Transform parent, string name, string label, string defaultValue, TMP_FontAsset font)
    {
        RectTransform row = MakeRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 28f));

        TMP_Text labelText = CreateText("Label", row, font, label, 21f,
            new Color32(92, 64, 40, 255), FontStyles.Bold, TextAlignmentOptions.Left,
            new Vector2(0f, 0f), new Vector2(0.38f, 1f), new Vector2(0f, 0.5f),
            Vector2.zero, Vector2.zero);
        labelText.textWrappingMode = TextWrappingModes.NoWrap;

        TMP_Text valueText = CreateText("Value", row, font, defaultValue, 21f,
            new Color32(67, 57, 47, 255), FontStyles.Bold, TextAlignmentOptions.Right,
            new Vector2(0.38f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
            Vector2.zero, Vector2.zero);
        valueText.textWrappingMode = TextWrappingModes.NoWrap;

        return valueText;
    }

    private static Button CreateNavButton(Transform parent, string name, string label, string sheetPath, TMP_FontAsset font)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().ToArray();
        Sprite normal = FindSprite(sprites, "_normal") ?? sprites.FirstOrDefault();
        Sprite hover = FindSprite(sprites, "_hover_0") ?? normal;
        Sprite pressed = FindSprite(sprites, "_pressed") ?? normal;
        Sprite disabled = FindSprite(sprites, "_disabled") ?? normal;

        RectTransform rect = MakeRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(260f, 64f));

        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = normal;
        image.type = Image.Type.Sliced;
        image.color = Color.white;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = hover,
            pressedSprite = pressed,
            selectedSprite = hover,
            disabledSprite = disabled
        };

        TMP_Text labelText = CreateText("Label", rect, font, label, 26f,
            Color.white, FontStyles.Bold, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        labelText.raycastTarget = false;

        return button;
    }

    private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, string value, float size,
        Color color, FontStyles style, TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        return rect;
    }

    private static Sprite LoadPrimarySprite(string assetPath)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath)
               ?? AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
    }

    private static Sprite FindSprite(Sprite[] sprites, string suffix)
    {
        return sprites.FirstOrDefault(s => s.name.EndsWith(suffix));
    }
}
