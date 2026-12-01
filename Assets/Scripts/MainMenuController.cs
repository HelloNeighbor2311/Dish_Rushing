using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private MusicTrackConfigSO menuTrack;
    [SerializeField] private Button rushHourButton;
    [SerializeField] private TMP_Text rushHourLockLabel;

    private void Start()
    {
        AudioManager.EnsureExists();
        if (AudioManager.Instance != null)
            AudioManager.Instance.EnterMenuAudio(menuTrack);

        RefreshRushHourButton();
    }

    private void RefreshRushHourButton()
    {
        if (rushHourButton == null) return;
        bool unlocked = GameSessionState.IsRushHourUnlocked;
        rushHourButton.interactable = unlocked;
        rushHourButton.onClick.RemoveAllListeners();
        rushHourButton.onClick.AddListener(StartRushHour);

        if (rushHourLockLabel != null)
        {
            rushHourLockLabel.gameObject.SetActive(!unlocked);
            if (!unlocked) rushHourLockLabel.text = "Thắng Ca Thường để mở";
        }
    }

    public void StartGame()
    {
        GameSessionState.SelectLevel(0);
        SceneLoader.LoadScene(SceneLoader.SceneEnum.GamePlay);
    }

    public void StartRushHour()
    {
        if (!GameSessionState.IsRushHourUnlocked) return;
        GameSessionState.SelectLevel(1);
        SceneLoader.LoadScene(SceneLoader.SceneEnum.GamePlay);
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
