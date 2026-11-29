using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Tutorial overlay (prefab Resources/TutorialUI): current objective, Skip button, screen-edge arrow.</summary>
public sealed class TutorialHud : MonoBehaviour
{
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private Button skipButton;
    [SerializeField] private RectTransform edgeArrow;

    [Header("Off-screen owner remark")]
    [SerializeField] private GameObject remarkPanel;
    [SerializeField] private TMP_Text remarkText;
    [SerializeField] private Sprite remarkSprite;
    [SerializeField, Min(1f)] private float remarkWidth = 520f;
    [SerializeField, Min(1f)] private float remarkMinHeight = 70f;
    [Tooltip("Horizontal and vertical space on each side of the text, in canvas units.")]
    [SerializeField] private Vector2 remarkPadding = new Vector2(28f, 20f);
    [SerializeField] private float remarkSeconds = 3.5f;

    private static TutorialHud instance;
    private Action onSkip;
    private float remarkUntil;
    private bool washingLayout;
    private Vector2 normalAnchor;
    private Vector2 normalPivot;
    private Vector2 normalPosition;
    private RectTransform remarkRect;

    public RectTransform EdgeArrow => edgeArrow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() { instance = null; }

    private void Awake()
    {
        var background = remarkPanel.GetComponent<UnityEngine.UI.Image>();
        remarkRect = background.rectTransform;
        if (remarkSprite != null) background.sprite = remarkSprite;
        background.type = background.hasBorder ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        remarkText.enableAutoSizing = false;
    }

    public static TutorialHud Get()
    {
        if (instance == null)
        {
            instance = Instantiate(Resources.Load<TutorialHud>("TutorialUI"));
            instance.name = "TutorialUI";
            instance.skipButton.onClick.AddListener(instance.OnSkipClicked);
            var panel = (RectTransform)instance.objectiveText.transform.parent;
            instance.normalAnchor = panel.anchorMin;
            instance.normalPivot = panel.pivot;
            instance.normalPosition = panel.anchoredPosition;
        }
        return instance;
    }

    public void Show(Action skip)
    {
        onSkip = skip;
        edgeArrow.gameObject.SetActive(false);
        remarkPanel.SetActive(false);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        onSkip = null;
        gameObject.SetActive(false);
    }

    public void SetObjective(string text)
    {
        objectiveText.text = text;
    }

    /// <summary>
    /// The washing screen has its own title where the objective normally sits, so the objective
    /// (and remarks under it) move to the top-left corner while it is open.
    /// </summary>
    public void SetWashingLayout(bool washing)
    {
        if (washingLayout == washing) return;
        washingLayout = washing;
        var panel = (RectTransform)objectiveText.transform.parent;
        panel.anchorMin = panel.anchorMax = washing ? new Vector2(0f, 1f) : normalAnchor;
        panel.pivot = washing ? new Vector2(0f, 1f) : normalPivot;
        panel.anchoredPosition = washing ? new Vector2(24f, -24f) : normalPosition;
        if (remarkPanel.activeSelf) FitRemark();
    }

    /// <summary>A short remark from the owner under the objective, for when her bubble is off screen.</summary>
    public void ShowRemark(string text)
    {
        remarkText.text = text;
        remarkPanel.SetActive(true);
        FitRemark();
        remarkUntil = Time.time + remarkSeconds;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (remarkRect != null && remarkPanel.activeInHierarchy) FitRemark();
    }

    private void FitRemark()
    {
        // Align with the objective at the top center, or its left edge while washing.
        float anchorX = ((RectTransform)remarkRect.parent).pivot.x;
        remarkRect.anchorMin = remarkRect.anchorMax = new Vector2(anchorX, 0f);
        remarkRect.pivot = new Vector2(anchorX, 1f);
        remarkRect.anchoredPosition = new Vector2(0f, remarkRect.anchoredPosition.y);

        float canvasWidth = ((RectTransform)transform).rect.width;
        float width = Mathf.Max(1f, Mathf.Min(remarkWidth, canvasWidth - 48f));
        float padX = Mathf.Clamp(remarkPadding.x, 0f, (width - 1f) * 0.5f);
        float padY = Mathf.Max(0f, remarkPadding.y);
        var label = remarkText.rectTransform;
        label.offsetMin = new Vector2(padX, padY);
        label.offsetMax = new Vector2(-padX, -padY);
        float textHeight = remarkText.GetPreferredValues(remarkText.text, width - 2f * padX, Mathf.Infinity).y;
        remarkRect.sizeDelta = new Vector2(width, Mathf.Max(remarkMinHeight, Mathf.Ceil(textHeight) + 2f * padY));
    }

    private void Update()
    {
        if (remarkPanel.activeSelf && Time.time >= remarkUntil) remarkPanel.SetActive(false);
    }

    private void OnSkipClicked()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        onSkip?.Invoke();
    }
}
