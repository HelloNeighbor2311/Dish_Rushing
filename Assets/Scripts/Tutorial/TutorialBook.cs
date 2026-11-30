using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>The illustrated handbook shown before the shop owner's practical lesson.</summary>
public sealed class TutorialBook : MonoBehaviour
{
    [Serializable]
    private struct Page
    {
        public string title;
        [TextArea] public string instruction;
        public string cue;
        public Sprite illustration;
    }

    [SerializeField] private Page[] pages;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text instruction;
    [SerializeField] private TMP_Text cue;
    [SerializeField] private TMP_Text counter;
    [SerializeField] private Image illustration;
    [SerializeField] private Button previous;
    [SerializeField] private Button next;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private Button practice;

    private int index;
    private string lastPageAction;
    private Action onPractice;
    private Action onClose;
    private bool wasUIMode;

    public static TutorialBook Open(bool firstShift, Action practiceAction, Action closeAction)
    {
        var book = Instantiate(Resources.Load<TutorialBook>("TutorialBook"));
        book.lastPageAction = firstShift ? "Vào ca" : "Trở lại ca";
        book.onPractice = practiceAction;
        book.onClose = closeAction;
        var input = InputModeManager.instance;
        book.wasUIMode = input != null && input.IsUIMode;
        if (input != null) input.EnterUIMode();
        book.previous.onClick.AddListener(() => book.ShowPage(book.index - 1));
        book.next.onClick.AddListener(book.NextPage);
        book.practice.onClick.AddListener(() => book.Finish(book.onPractice));
        book.ShowPage(0);
        book.next.Select();
        return book;
    }

    private void NextPage()
    {
        if (index == pages.Length - 1) Finish(onClose);
        else ShowPage(index + 1);
    }

    private void ShowPage(int pageIndex)
    {
        index = Mathf.Clamp(pageIndex, 0, pages.Length - 1);
        Page page = pages[index];
        title.text = page.title;
        instruction.text = page.instruction;
        cue.text = page.cue;
        illustration.sprite = page.illustration;
        counter.text = $"{index + 1} / {pages.Length}";
        previous.interactable = index > 0;
        SetNeighbours(practice, null, index > 0 ? previous : next);
        SetNeighbours(previous, practice, next);
        SetNeighbours(next, index > 0 ? previous : practice, null);
        if (index == 0 && EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == previous.gameObject) next.Select();
        nextLabel.text = index == pages.Length - 1 ? lastPageAction : "Trang sau";
    }

    private static void SetNeighbours(Button button, Button left, Button right)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = left,
            selectOnRight = right
        };
    }

    private void Finish(Action action)
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (!wasUIMode && InputModeManager.instance != null) InputModeManager.instance.EnterGameplayMode();
        Destroy(gameObject);
        action?.Invoke();
    }
}
