using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MergeMenuRouteTests
{
    private static readonly string[] Unlocks = { GameSessionState.RushHourUnlockedKey, GameSessionState.HellUnlockedKey };

    [UnitySetUp]
    public IEnumerator OpenMenu()
    {
        foreach (var key in Unlocks)
        {
            SessionState.SetInt(nameof(MergeMenuRouteTests) + key, PlayerPrefs.GetInt(key, -1));
            PlayerPrefs.SetInt(key, 1);
        }
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        yield return new EnterPlayMode();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator RestoreUnlocks()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        foreach (var key in Unlocks)
        {
            int old = SessionState.GetInt(nameof(MergeMenuRouteTests) + key, -1);
            if (old == -1) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetInt(key, old);
        }
        PlayerPrefs.Save();
    }

    [UnityTest]
    public IEnumerator OpenRushHour() => SelectShift("rushHourButton", ShiftMode.RushHour);

    [UnityTest]
    public IEnumerator OpenHell() => SelectShift("hellButton", ShiftMode.Hell);

    private static IEnumerator SelectShift(string field, ShiftMode mode)
    {
        var controller = Object.FindFirstObjectByType<MainMenuController>();
        Assert.IsNotNull(controller);
        var button = new SerializedObject(controller).FindProperty(field).objectReferenceValue as Button;
        Assert.IsNotNull(button);
        Assert.IsTrue(button.isActiveAndEnabled && button.interactable);
        button.onClick.Invoke();
        float deadline = Time.realtimeSinceStartup + 8f;
        while (SceneManager.GetActiveScene().name != "GamePlay" && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return null;
        Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
        Assert.AreEqual(mode, GameSessionState.CurrentLevel.mode);
        Assert.IsNotNull(Object.FindFirstObjectByType<LevelBootstrapper>());
        Assert.AreEqual(mode == ShiftMode.Hell, Object.FindFirstObjectByType<HellShiftDirector>() != null);
    }
}
