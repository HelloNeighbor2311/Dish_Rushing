using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A click-through overlay shared by the restaurant and the washing screen.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ShiftWarningBorder : UnityEngine.UI.Graphic
{
    private RectTransform badge;
    private TMP_Text label;
    private int displayedSeconds = -2;
    private readonly Vector3[] barCorners = new Vector3[4];

    public static ShiftWarningBorder Create(Transform owner)
    {
        var root = new GameObject("Shift time warning", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(ShiftWarningBorder));
        root.transform.SetParent(owner, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 17; // The washing screen uses 10 and the Hell shift overlay uses 16.
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var border = root.GetComponent<ShiftWarningBorder>();
        border.raycastTarget = false;
        border.color = new Color32(225, 45, 46, 255);

        var background = new GameObject("Warning badge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        border.badge = (RectTransform)background.transform;
        border.badge.SetParent(root.transform, false);
        var image = background.GetComponent<UnityEngine.UI.Image>();
        image.color = new Color32(117, 26, 31, 245);
        image.raycastTarget = false;
        var text = new GameObject("Time", typeof(RectTransform), typeof(TextMeshProUGUI));
        border.label = text.GetComponent<TextMeshProUGUI>();
        var rect = border.label.rectTransform;
        rect.SetParent(border.badge, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        border.label.raycastTarget = false;
        border.label.alignment = TextAlignmentOptions.Center;
        border.label.fontStyle = FontStyles.Bold;
        border.label.fontSize = 26;
        return border;
    }

    public void Display(float elapsed, float remaining, UnityEngine.UI.Image timer)
    {
        float alpha = 0f;
        if (elapsed < 2f)
        {
            alpha = SettingsMenuController.ReduceTimerFlashes
                ? 0.45f
                : 0.62f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * elapsed));
        }
        canvasRenderer.SetAlpha(alpha);

        bool miniClock = DishWashingMode.IsOpen || timer == null || !timer.isActiveAndEnabled;
        int seconds = miniClock ? Mathf.CeilToInt(remaining) : -1;
        if (seconds != displayedSeconds)
        {
            badge.sizeDelta = miniClock ? new Vector2(118, 44) : new Vector2(32, 32);
            label.text = miniClock ? $"!  {seconds / 60}:{seconds % 60:00}" : "!";
            displayedSeconds = seconds;
        }
        if (miniClock)
        {
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(0, 1);
            badge.anchoredPosition = new Vector2(18, -18);
        }
        else
        {
            // Follow the authored HUD bar even if its canvas scales differently.
            timer.rectTransform.GetWorldCorners(barCorners);
            var hud = timer.canvas.rootCanvas;
            var camera = hud.renderMode == RenderMode.ScreenSpaceOverlay ? null : hud.worldCamera;
            Vector2 edge = RectTransformUtility.WorldToScreenPoint(camera, (barCorners[2] + barCorners[3]) * 0.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, edge, null, out var point);
            badge.anchorMin = badge.anchorMax = rectTransform.pivot;
            badge.pivot = new Vector2(1, 0.5f);
            badge.anchoredPosition = point;
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect outer = rectTransform.rect;
        float depth = 0.075f * Mathf.Min(outer.width, outer.height);
        Rect inner = Rect.MinMaxRect(outer.xMin + depth, outer.yMin + depth,
            outer.xMax - depth, outer.yMax - depth);
        AddCorners(mesh, outer, color);
        AddCorners(mesh, inner, new Color(color.r, color.g, color.b, 0f));
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            mesh.AddTriangle(i, next, next + 4);
            mesh.AddTriangle(i, next + 4, i + 4);
        }
    }

    private static void AddCorners(VertexHelper mesh, Rect rect, Color32 tint)
    {
        mesh.AddVert(new Vector2(rect.xMin, rect.yMin), tint, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMin, rect.yMax), tint, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMax), tint, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMin), tint, Vector2.zero);
    }
}
