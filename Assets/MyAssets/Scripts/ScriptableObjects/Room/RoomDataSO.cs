using UnityEngine;

[CreateAssetMenu(fileName = "Room_", menuName = "SlotGame/Room/RoomData")]
public class RoomDataSO : ScriptableObject
{
    public RoomType Type;
    public EnemyData[] PossibleEnemies;
    [Header("Regular enemies (PossibleEnemies)")]
    [Range(0, 4)] public int EnemyCount = 1;

    [Header("Optional extra tiers (boss rooms); total spawned is capped at 4")]
    public EnemyData[] ElitePool;
    [Range(0, 4)] public int EliteCount;
    public EnemyData[] BossPool;
    [Range(0, 4)] public int BossCount;

    public RoomLayoutPreset Layout;

    [Header("Audio (optional)")]
    [Tooltip("Looping music for this room. Empty = the floor playlist (boss rooms fall back to AudioManager's boss music). For ambush rooms this is the ambush fight music.")]
    public AudioClip Music;
}