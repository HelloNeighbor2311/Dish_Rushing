using UnityEngine;

/// <summary>Music track metadata used by AudioManager and MusicBeatClock.</summary>
[CreateAssetMenu(menuName = "ScriptableObject/Music Track Config")]
public sealed class MusicTrackConfigSO : ScriptableObject
{
    public AudioClip clip;
    [Min(30f)] public float bpm = 120f;
    [Min(1)] public int beatsPerBar = 4;
    [Min(0f)] public float firstBeatOffsetSec = 0f;
    [Range(0f, 1f)] public float defaultVolume = 1f;
}
