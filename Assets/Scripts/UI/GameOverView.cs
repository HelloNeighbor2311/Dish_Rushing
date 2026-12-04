using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// View controller for the end-of-shift result overlay prefab (<c>Resources/GameOverUI</c>).
/// Matches the PauseUI visual theme using pixel-art panels, titles, and sprite-swapped buttons.
/// </summary>
public sealed class GameOverView : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private RectTransform overlayRoot;
    [SerializeField] private RectTransform fireworksLayer;

    [Header("Title")]
    [SerializeField] private Image titleImage;
    [SerializeField] private Sprite winTitleSprite;
    [SerializeField] private Sprite loseTitleSprite;

    [Header("Summary")]
    [SerializeField] private TMP_Text reasonText;
    [SerializeField] private TMP_Text deliveredValueText;
    [SerializeField] private TMP_Text pendingValueText;
    [SerializeField] private TMP_Text mistakesValueText;
    [SerializeField] private TMP_Text moneyValueText;
    [SerializeField] private TMP_Text rankText;

    [Header("Buttons & Notice")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private TMP_Text nextLevelNotice;

    public RectTransform OverlayRect => overlayRoot;
    public RectTransform FireworksLayer => fireworksLayer;

    public string SummaryText
    {
        get
        {
            string reason = reasonText != null && reasonText.gameObject.activeSelf && !string.IsNullOrEmpty(reasonText.text)
                ? reasonText.text + "\n"
                : string.Empty;
            string delivered = deliveredValueText != null ? deliveredValueText.text : string.Empty;
            string pending = pendingValueText != null ? pendingValueText.text : string.Empty;
            string mistakes = mistakesValueText != null ? mistakesValueText.text : string.Empty;
            string money = moneyValueText != null ? moneyValueText.text : string.Empty;
            string rank = rankText != null && rankText.gameObject.activeSelf && !string.IsNullOrEmpty(rankText.text)
                ? "\n" + rankText.text
                : string.Empty;
            return reason +
                   $"Đã giao: {delivered}\n" +
                   $"Chờ giao: {pending}\n" +
                   $"Lỗi: {mistakes}\n" +
                   $"Tiền: {money}" +
                   rank;
        }
    }

    public void BindButtons(UnityAction onRetry, UnityAction onNextLevel, UnityAction onMainMenu)
    {
        if (retryButton != null)
        {
            retryButton.onClick.RemoveAllListeners();
            if (onRetry != null) retryButton.onClick.AddListener(onRetry);
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.RemoveAllListeners();
            if (onNextLevel != null) nextLevelButton.onClick.AddListener(onNextLevel);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            if (onMainMenu != null) mainMenuButton.onClick.AddListener(onMainMenu);
        }
    }

    public void ShowResult(bool won, string reasonLine, string delivered, string pending, string mistakes, string money)
    {
        ShowResult(won, reasonLine, delivered, pending, mistakes, money, won, string.Empty);
    }

    public void ShowResult(bool won, string reasonLine, string delivered, string pending, string mistakes, string money,
        bool hasNextLevel, string rankOrBestText)
    {
        if (titleImage != null)
            titleImage.sprite = won ? winTitleSprite : loseTitleSprite;

        if (reasonText != null)
        {
            bool hasReason = !string.IsNullOrEmpty(reasonLine);
            reasonText.text = hasReason ? reasonLine : string.Empty;
            reasonText.gameObject.SetActive(hasReason);
        }

        if (deliveredValueText != null) deliveredValueText.text = delivered;
        if (pendingValueText != null) pendingValueText.text = pending;
        if (mistakesValueText != null) mistakesValueText.text = mistakes;
        if (moneyValueText != null) moneyValueText.text = money;

        if (rankText != null)
        {
            bool hasRank = !string.IsNullOrEmpty(rankOrBestText);
            rankText.text = hasRank ? rankOrBestText : string.Empty;
            rankText.gameObject.SetActive(hasRank);
        }

        if (nextLevelButton != null)
            nextLevelButton.gameObject.SetActive(won && hasNextLevel);

        if (nextLevelNotice != null)
            nextLevelNotice.gameObject.SetActive(false);

        if (overlayRoot != null)
            overlayRoot.gameObject.SetActive(true);
        else
            gameObject.SetActive(true);
    }

    public void ShowNextLevelNotice()
    {
        if (nextLevelNotice != null)
            nextLevelNotice.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (nextLevelNotice != null)
            nextLevelNotice.gameObject.SetActive(false);

        if (overlayRoot != null)
            overlayRoot.gameObject.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}
