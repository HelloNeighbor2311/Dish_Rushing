using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private MusicTrackConfigSO menuTrack;
    [SerializeField] private GameObject menuButtons;
    [SerializeField] private GameObject shiftPopup;
    [SerializeField] private Button playButton;
    [SerializeField] private Button rushHourButton;
    [SerializeField] private Button hellButton;
    [SerializeField] private TMP_Text hellLockLabel;

    private void Start()
    {
        AudioManager.EnsureExists();
        if (AudioManager.Instance != null)
            AudioManager.Instance.EnterMenuAudio(menuTrack);
    }

    public void StartGame()
    {
        if (!GameSessionState.IsRushHourUnlocked)
        {
            StartRegular();
            return;
        }

        bool canPlayHell = GameSessionState.IsHellUnlocked;
        hellButton.interactable = canPlayHell;
        hellLockLabel.gameObject.SetActive(!canPlayHell);
        menuButtons.SetActive(false);
        shiftPopup.SetActive(true);
        rushHourButton.Select();
    }

    public void CloseShiftPopup()
    {
        shiftPopup.SetActive(false);
        menuButtons.SetActive(true);
        playButton.Select();
    }

    public void StartRegular()
    {
        LoadShift(0);
    }

    public void StartRushHour()
    {
        if (GameSessionState.IsRushHourUnlocked)
            LoadShift(1);
    }

    public void StartHell()
    {
        if (GameSessionState.IsRushHourUnlocked && GameSessionState.IsHellUnlocked)
            LoadShift(2);
    }

    private static void LoadShift(int index)
    {
        GameSessionState.SelectLevel(index);
        SceneLoader.LoadScene(SceneLoader.SceneEnum.GamePlay);
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
