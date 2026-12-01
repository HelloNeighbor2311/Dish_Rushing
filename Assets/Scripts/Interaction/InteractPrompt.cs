using TMPro;
using UnityEngine;

public sealed class InteractPrompt : MonoBehaviour
{
    [SerializeField] private RectTransform panel;
    [SerializeField] private TMP_Text label;
    private static InteractPrompt instance;
    private RectTransform canvasRect;
    private Camera worldCamera;
    private Vector3 position;

    public static InteractPrompt Instance
    {
        get
        {
            if (instance == null)
            {
                var prefab = Resources.Load<InteractPrompt>("InteractPromptUI");
                if (prefab != null) instance = Instantiate(prefab);
            }
            return instance;
        }
    }

    private void Awake() => canvasRect = (RectTransform)transform;

    public void Show(Vector3 worldPosition, string text)
    {
        position = worldPosition;
        if (label.text != text) label.text = text;
        UpdatePosition();
    }

    private void LateUpdate()
    {
        if (panel.gameObject.activeSelf) UpdatePosition();
    }

    private void UpdatePosition()
    {
        if (worldCamera == null || !worldCamera.isActiveAndEnabled) worldCamera = Camera.main;
        if (worldCamera != null)
        {
            Vector3 screenPosition = worldCamera.WorldToScreenPoint(position);
            if (screenPosition.z >= 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screenPosition, null, out Vector2 point))
            {
                panel.anchoredPosition = point;
                if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
                return;
            }
        }
        Hide();
    }

    public void Hide()
    {
        if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
    }
}
