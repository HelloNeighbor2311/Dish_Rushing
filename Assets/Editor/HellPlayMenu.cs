using UnityEditor;

/// <summary>Local playtest shortcut; does not unlock or change saved player progression.</summary>
public static class HellPlayMenu
{
    [MenuItem("Tools/Dish Rushing/Chay thu Hell (khi dang Play)")]
    private static void PlayHell()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Thử màn Hell", "Bấm Play trong Unity trước, rồi chọn lại mục này.", "OK");
            return;
        }
        GameSessionState.SelectLevel(2);
        UnityEngine.Time.timeScale = 1f;
        SceneLoader.LoadScene(SceneLoader.SceneEnum.GamePlay);
    }
}
