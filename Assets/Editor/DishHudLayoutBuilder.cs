using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>Authors the GamePlay HUD as regular scene objects so designers can edit it in the Hierarchy.</summary>
public static class DishHudLayoutBuilder
{
    private const string ArtFolder = "Assets/Textures/UI/HUD";
    private const string FontPath = "Assets/Fonts/DishRushingVietnamese SDF.asset";
    private const string PanelPath = "Assets/Textures/UI/Navigation/Panels/panel_menu_cream.png";

    [MenuItem("Tools/Dish Rushing/Rebuild editable HUD")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/GamePlay.unity")
        {
            Debug.LogError("Open Assets/Scenes/GamePlay.unity before rebuilding the HUD.");
            return;
        }

        HudStats stats = Object.FindFirstObjectByType<HudStats>();
        if (stats == null)
        {
            Debug.LogError("The GamePlay scene does not contain HudStats.");
            return;
        }

        EnsureAssets();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);
        if (font == null || panelSprite == null)
        {
            Debug.LogError("Could not load the HUD font or the PauseUI cream panel sprite.");
            return;
        }

        Transform old = stats.transform.Find("HUD");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject hud = new GameObject("HUD", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(hud, "Rebuild editable HUD");
        RectTransform root = hud.GetComponent<RectTransform>();
        root.SetParent(stats.transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.SetAsLastSibling();

        Sprite bowl = LoadIcon("icon_bowl.png");
        Sprite clock = LoadIcon("icon_clock.png");
        Sprite stamina = LoadIcon("icon_stamina.png");
        Sprite coin = LoadIcon("icon_coin.png");
        Sprite bottle = LoadIcon("icon_booster.png");
        Sprite slotSprite = LoadIcon("icon_slot.png");

        RectTransform status = Panel(root, "ShiftStatus", new Vector2(24, -22), new Vector2(320, 174),
            new Vector2(0, 1), new Vector2(0, 1), panelSprite);
        MakeImage(status, "BrokenBowlIcon", bowl, new Vector2(12, -10), new Vector2(30, 30));
        TMP_Text brokenTitle = Label(status, "BrokenLabel", "\u0110\u00c3 V\u1ee0", new Vector2(49, -12),
            new Vector2(145, 25), font, 14, TextAlignmentOptions.MidlineLeft);
        TMP_Text brokenValue = Label(status, "BrokenCount", "0/3", new Vector2(231, -12),
            new Vector2(70, 25), font, 18, TextAlignmentOptions.MidlineRight);

        MakeImage(status, "ClockIcon", clock, new Vector2(13, -49), new Vector2(24, 24));
        Label(status, "TimerLabel", "TH\u1edcI GIAN", new Vector2(44, -50), new Vector2(125, 23),
            font, 14, TextAlignmentOptions.MidlineLeft);
        TMP_Text timerText = Label(status, "TimerValue", "02:00", new Vector2(225, -49),
            new Vector2(69, 23), font, 17, TextAlignmentOptions.MidlineRight);
        Image timerTrack = Bar(status, "TimerTrack", new Vector2(15, -79), new Vector2(286, 9));

        MakeImage(status, "StaminaIcon", stamina, new Vector2(13, -106), new Vector2(24, 24));
        TMP_Text staminaText = Label(status, "StaminaLabel", "TH\u1ec2 L\u1ef0C  100%", new Vector2(44, -106),
            new Vector2(250, 23), font, 14, TextAlignmentOptions.MidlineLeft);
        Image staminaTrack = Bar(status, "StaminaTrack", new Vector2(15, -137), new Vector2(286, 9));

        RectTransform progress = Panel(root, "CleanProgress", new Vector2(-24, -22),
            new Vector2(236, 70), Vector2.one, Vector2.one, panelSprite);
        MakeImage(progress, "BowlIcon", bowl, new Vector2(12, -12), new Vector2(32, 32));
        TMP_Text cleanText = Label(progress, "CleanCount", "B\u00c1T S\u1ea0CH: 0/10",
            new Vector2(51, -13), new Vector2(172, 26), font, 16, TextAlignmentOptions.MidlineLeft);
        Label(progress, "CleanCaption", "M\u1ee4C TI\u00caU CA", new Vector2(52, -43), new Vector2(170, 18),
            font, 10, TextAlignmentOptions.MidlineLeft, new Color32(151, 90, 49, 255));

        RectTransform money = Panel(root, "CurrentPay", new Vector2(24, 24),
            new Vector2(210, 62), Vector2.zero, Vector2.zero, panelSprite);
        MakeImageAt(money, "CoinIcon", coin, new Vector2(13, 15), new Vector2(32, 32));
        TMP_Text moneyText = LabelAt(money, "PayValue", "0 \u0111", new Vector2(53, 5),
            new Vector2(145, 29), font, 20, TextAlignmentOptions.MidlineLeft, new Color32(100, 57, 31, 255), Vector2.zero);
        LabelAt(money, "PayCaption", "TI\u1ec0N C\u00d4NG", new Vector2(54, 44), new Vector2(142, 16),
            font, 10, TextAlignmentOptions.MidlineLeft, new Color32(151, 90, 49, 255), Vector2.zero);

        RectTransform carry = Panel(root, "CarriedBowls", new Vector2(24, 89),
            new Vector2(210, 54), Vector2.zero, Vector2.zero, panelSprite);
        MakeImageAt(carry, "CarryIcon", bowl, new Vector2(12, 10), new Vector2(32, 32));
        TMP_Text carryText = LabelAt(carry, "CarryCount", "\u0110ANG MANG: 0/4",
            new Vector2(50, 10), new Vector2(150, 32), font, 14, TextAlignmentOptions.MidlineLeft,
            new Color32(100, 57, 31, 255), Vector2.zero);
        HideOldHud("PlayerInfoPanel", "PlayerInfoScorePanel", "MoneyPanel", "TimerBackground");
        CountDownTime clockScript = Object.FindFirstObjectByType<CountDownTime>();
        if (clockScript != null)
        {
            if (clockScript.timerFill != null) HideObject(clockScript.timerFill.gameObject);
            if (clockScript.timerText != null) HideObject(clockScript.timerText.gameObject);
        }

        ConfigureBooster(root, font, bottle, slotSprite);
        Assign(stats, moneyText, brokenValue, timerText, timerTrack, staminaText,
            staminaTrack, cleanText, carryText, clockScript);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Editable HUD rebuilt. Expand GameUI > HUD to adjust each panel and icon.");
    }

    private static void Assign(HudStats stats, TMP_Text money, TMP_Text broken, TMP_Text timer,
        Image timerFill, TMP_Text staminaText, Image staminaFill, TMP_Text clean, TMP_Text carry,
        CountDownTime clock)
    {
        var serialized = new SerializedObject(stats);
        serialized.FindProperty("moneyText").objectReferenceValue = money;
        serialized.FindProperty("needWashingText").objectReferenceValue = null;
        serialized.FindProperty("brokenBowlText").objectReferenceValue = broken;
        serialized.FindProperty("timerText").objectReferenceValue = timer;
        serialized.FindProperty("timerFill").objectReferenceValue = timerFill;
        serialized.FindProperty("staminaText").objectReferenceValue = staminaText;
        serialized.FindProperty("staminaFill").objectReferenceValue = staminaFill;
        serialized.FindProperty("cleanProgressText").objectReferenceValue = clean;
        serialized.FindProperty("carryCountText").objectReferenceValue = carry;
        serialized.FindProperty("shiftTimer").objectReferenceValue = clock;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(stats);
        if (clock != null)
        {
            clock.timerFill = timerFill;
            clock.timerText = timer;
            EditorUtility.SetDirty(clock);
        }
    }

    private static void ConfigureBooster(RectTransform root, TMP_FontAsset font, Sprite bottle, Sprite slotSprite)
    {
        ChefHelpHud help = Object.FindFirstObjectByType<ChefHelpHud>();
        if (help == null) return;
        Button button = help.GetComponentInChildren<Button>(true);
        if (button == null)
        {
            GameObject slotObject = new GameObject("BoosterSlot", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(slotObject, "Create booster slot");
            button = slotObject.GetComponent<Button>();
            Image slotImage = slotObject.GetComponent<Image>();
            slotImage.sprite = slotSprite;
            slotImage.raycastTarget = true;
            button.targetGraphic = slotImage;

            GameObject iconObject = new GameObject("BoosterIcon", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(iconObject, "Create booster icon");
            iconObject.transform.SetParent(slotObject.transform, false);
            Image newIcon = iconObject.GetComponent<Image>();
            newIcon.sprite = bottle;
            newIcon.preserveAspect = true;
            newIcon.raycastTarget = false;

            LabelAt(slotObject.transform, "BoosterCount", "",
                new Vector2(24, 24), new Vector2(22, 20), font, 12,
                TextAlignmentOptions.BottomRight, new Color32(91, 55, 34, 255), Vector2.zero);
        }

        RectTransform boosterCard = Panel(root, "BoosterItem", new Vector2(240, 20),
            new Vector2(204, 62), Vector2.zero, Vector2.zero,
            AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath));
        RectTransform slot = button.GetComponent<RectTransform>();
        Undo.RecordObject(slot, "Move booster slot into HUD");
        slot.SetParent(boosterCard, false);
        slot.anchorMin = slot.anchorMax = Vector2.zero;
        slot.pivot = Vector2.zero;
        slot.anchoredPosition = new Vector2(7, 7);
        slot.sizeDelta = new Vector2(48, 48);
        Image background = button.GetComponent<Image>();
        background.sprite = slotSprite;
        background.type = Image.Type.Simple;
        background.color = Color.white;
        background.raycastTarget = true;

        Image item = null;
        TMP_Text count = null;
        foreach (Image child in button.GetComponentsInChildren<Image>(true))
            if (child != background) { item = child; break; }
        foreach (TMP_Text child in button.GetComponentsInChildren<TMP_Text>(true)) count = child;
        SerializedObject helpSerialized = new SerializedObject(help);
        helpSerialized.FindProperty("slot").objectReferenceValue = button;
        helpSerialized.FindProperty("icon").objectReferenceValue = item;
        helpSerialized.FindProperty("quantity").objectReferenceValue = count;
        helpSerialized.ApplyModifiedPropertiesWithoutUndo();
        if (item != null)
        {
            item.sprite = bottle;
            item.preserveAspect = true;
            item.raycastTarget = false;
            RectTransform iconRect = item.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0, 2);
            iconRect.sizeDelta = new Vector2(30, 30);
        }
        if (count != null)
        {
            count.font = font;
            count.fontSize = 15;
            count.color = new Color32(91, 55, 34, 255);
            count.raycastTarget = false;
        }

        LabelAt(boosterCard, "BoosterCaption", "V\u1eacT PH\u1ea8M H\u1ed6 TR\u1ee2", new Vector2(65, 40),
            new Vector2(128, 20), font, 12, TextAlignmentOptions.MidlineLeft, new Color32(100, 57, 31, 255), Vector2.zero);
        LabelAt(boosterCard, "BoosterKey", "NH\u1ea4N R \u0110\u1ec2 D\u00d9NG", new Vector2(65, 16),
            new Vector2(128, 18), font, 10, TextAlignmentOptions.MidlineLeft,
            new Color32(151, 90, 49, 255), Vector2.zero);
    }

    private static void HideOldHud(params string[] objectNames)
    {
        foreach (string name in objectNames)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null) HideObject(obj);
        }
    }

    private static void HideObject(GameObject obj)
    {
        Undo.RecordObject(obj, "Hide old HUD element");
        obj.SetActive(false);
    }

    private static RectTransform Panel(Transform parent, string name, Vector2 position,
        Vector2 size, Vector2 anchor, Vector2 pivot, Sprite sprite)
    {
        RectTransform rect = Rect(name, parent, anchor, pivot, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.raycastTarget = false;
        return rect;
    }

    private static Image Bar(Transform parent, string name, Vector2 position, Vector2 size)
    {
        RectTransform rect = Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), position, size);
        Image track = rect.gameObject.AddComponent<Image>();
        track.color = new Color32(103, 64, 39, 255);
        track.raycastTarget = false;
        RectTransform fillRect = Rect("Fill", rect, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.pivot = new Vector2(0.5f, 0.5f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fill = fillRect.gameObject.AddComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fill.color = new Color32(69, 157, 92, 255);
        fill.raycastTarget = false;
        return fill;
    }

    private static Image MakeImage(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
    {
        RectTransform rect = Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static Image MakeImageAt(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
    {
        RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.zero, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Label(Transform parent, string name, string value, Vector2 position,
        Vector2 size, TMP_FontAsset font, float fontSize, TextAlignmentOptions alignment,
        Color? color = null)
    {
        RectTransform rect = Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), position, size);
        TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = color ?? new Color32(100, 57, 31, 255);
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static TMP_Text LabelAt(Transform parent, string name, string value, Vector2 position,
        Vector2 size, TMP_FontAsset font, float fontSize, TextAlignmentOptions alignment,
        Color color, Vector2 anchor)
    {
        RectTransform rect = Rect(name, parent, anchor, anchor, position, size);
        TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot,
        Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void EnsureAssets()
    {
        if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/Textures/UI", "HUD");
        if (!AssetDatabase.IsValidFolder("Assets/Fonts")) AssetDatabase.CreateFolder("Assets", "Fonts");

        WriteIcon("icon_bowl.png", DrawBowl);
        WriteIcon("icon_clock.png", DrawClock);
        WriteIcon("icon_stamina.png", DrawBolt);
        WriteIcon("icon_coin.png", DrawCoin);
        WriteIcon("icon_booster.png", DrawBottle);
        WriteIcon("icon_slot.png", DrawSlot);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string name in new[] { "icon_bowl.png", "icon_clock.png", "icon_stamina.png", "icon_coin.png", "icon_booster.png", "icon_slot.png" })
            ConfigurePixelSprite(ArtFolder + "/" + name);

        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath) == null)
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (source == null) source = Resources.GetBuiltinResource<Font>("Arial.ttf");
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic);
            font.name = "Dish Rushing Vietnamese SDF";
            AssetDatabase.CreateAsset(font, FontPath);
            if (font.material != null) AssetDatabase.AddObjectToAsset(font.material, FontPath);
            foreach (Texture2D atlas in font.atlasTextures)
                if (atlas != null) AssetDatabase.AddObjectToAsset(atlas, FontPath);
            AssetDatabase.SaveAssets();
        }
    }

    private static Sprite LoadIcon(string fileName) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/" + fileName);

    private static void WriteIcon(string fileName, System.Action<Color32[,]> draw)
    {
        string path = ArtFolder + "/" + fileName;
        if (File.Exists(path)) return;
        var pixels = new Color32[16, 16];
        draw(pixels);
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        var flat = new Color32[16 * 16];
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++) flat[y * 16 + x] = pixels[x, y];
        texture.SetPixels32(flat);
        texture.Apply(false, false);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    private static void ConfigurePixelSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    private static Color32 Brown = new Color32(84, 47, 28, 255);
    private static Color32 Cream = new Color32(255, 237, 187, 255);
    private static Color32 Gold = new Color32(240, 170, 55, 255);
    private static Color32 Aqua = new Color32(65, 166, 153, 255);
    private static void P(Color32[,] p, int x, int y, Color32 c)
    { if (x >= 0 && x < 16 && y >= 0 && y < 16) p[x, y] = c; }
    private static void H(Color32[,] p, int x0, int x1, int y, Color32 c)
    { for (int x = x0; x <= x1; x++) P(p, x, y, c); }
    private static void V(Color32[,] p, int x, int y0, int y1, Color32 c)
    { for (int y = y0; y <= y1; y++) P(p, x, y, c); }
    private static void FillEllipse(Color32[,] p, int cx, int cy, int rx, int ry, Color32 c)
    {
        for (int y = cy - ry; y <= cy + ry; y++)
        for (int x = cx - rx; x <= cx + rx; x++)
            if (rx > 0 && ry > 0 && Mathf.Pow((x - cx) / (float)rx, 2) + Mathf.Pow((y - cy) / (float)ry, 2) <= 1f) P(p, x, y, c);
    }
    private static void Ring(Color32[,] p, int cx, int cy, int rx, int ry, Color32 outer, Color32 inner)
    {
        FillEllipse(p, cx, cy, rx, ry, outer);
        FillEllipse(p, cx, cy, Mathf.Max(1, rx - 1), Mathf.Max(1, ry - 1), inner);
    }
    private static void Line(Color32[,] p, int x0, int y0, int x1, int y1, Color32 c)
    {
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1, error = dx + dy;
        while (true)
        {
            P(p, x0, y0, c);
            if (x0 == x1 && y0 == y1) break;
            int twice = 2 * error;
            if (twice >= dy) { error += dy; x0 += sx; }
            if (twice <= dx) { error += dx; y0 += sy; }
        }
    }
    private static void DrawBowl(Color32[,] p)
    {
        Ring(p, 8, 11, 7, 3, Brown, Cream);
        FillEllipse(p, 8, 11, 4, 1, Aqua);
        H(p, 2, 13, 10, Brown); H(p, 3, 12, 9, Cream); H(p, 4, 11, 8, Cream);
        H(p, 5, 10, 7, Cream); H(p, 6, 9, 6, Cream); H(p, 7, 8, 5, Brown);
        V(p, 4, 8, 9, Brown); V(p, 11, 8, 9, Brown);
    }
    private static void DrawClock(Color32[,] p)
    {
        Ring(p, 8, 8, 7, 7, Brown, Cream);
        V(p, 7, 12, 13, Gold); H(p, 8, 9, 12, Gold);
        Line(p, 8, 8, 8, 12, Brown); Line(p, 8, 8, 12, 8, Brown);
        P(p, 8, 8, Gold);
    }
    private static void DrawBolt(Color32[,] p)
    {
        Line(p, 9, 14, 5, 8, Brown); Line(p, 9, 14, 10, 9, Brown);
        Line(p, 10, 9, 7, 9, Brown); Line(p, 7, 9, 11, 2, Brown);
        Line(p, 11, 2, 10, 7, Brown); Line(p, 10, 7, 13, 7, Brown);
        Line(p, 13, 7, 9, 14, Brown);
        Line(p, 9, 12, 7, 8, Gold); Line(p, 7, 8, 9, 8, Gold);
        Line(p, 9, 8, 11, 4, Gold); Line(p, 11, 4, 10, 8, Gold);
        Line(p, 10, 8, 12, 8, Gold); Line(p, 12, 8, 9, 12, Gold);
    }
    private static void DrawCoin(Color32[,] p)
    {
        Ring(p, 8, 8, 7, 7, Brown, Gold);
        Ring(p, 8, 8, 5, 5, new Color32(255, 220, 115, 255), Gold);
        H(p, 6, 9, 11, Brown); V(p, 6, 9, 10, Brown); H(p, 6, 9, 8, Brown);
        V(p, 9, 6, 8, Brown); H(p, 6, 9, 5, Brown); V(p, 7, 4, 12, Brown);
    }
    private static void DrawBottle(Color32[,] p)
    {
        H(p, 6, 9, 14, Brown); H(p, 6, 9, 13, Gold);
        V(p, 6, 11, 12, Brown); V(p, 9, 11, 12, Brown);
        H(p, 5, 10, 10, Brown); H(p, 4, 11, 3, Brown);
        V(p, 4, 4, 9, Brown); V(p, 11, 4, 9, Brown);
        for (int y = 4; y <= 9; y++) H(p, 5, 10, y, Cream);
        H(p, 5, 10, 4, Aqua); H(p, 5, 10, 5, Aqua);
        V(p, 7, 6, 8, Gold); V(p, 8, 6, 8, Gold);
    }
    private static void DrawSlot(Color32[,] p)
    {
        FillEllipse(p, 12, 12, 11, 11, Brown);
        FillEllipse(p, 12, 12, 9, 9, Gold);
        FillEllipse(p, 12, 12, 7, 7, Cream);
        P(p, 5, 18, Color.white); P(p, 6, 18, Color.white);
    }
}
