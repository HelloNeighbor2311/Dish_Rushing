using UnityEngine;

/// <summary>Ordered list of playable levels stored at <c>Resources/LevelCatalog</c>.</summary>
[CreateAssetMenu(menuName = "ScriptableObject/Level Catalog")]
public sealed class LevelCatalogSO : ScriptableObject
{
    public LevelConfigSO[] levels;

    public int Count => levels != null ? levels.Length : 0;

    public LevelConfigSO GetLevel(int index)
    {
        if (levels == null || levels.Length == 0) return null;
        return levels[Mathf.Clamp(index, 0, levels.Length - 1)];
    }
}
