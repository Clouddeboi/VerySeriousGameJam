using UnityEngine;

// One asset per dungeon floor. MapRunner.Floors lists them in order.
[CreateAssetMenu(fileName = "Floor_", menuName = "SlotGame/Map/FloorConfig")]
public class FloorConfigSO : ScriptableObject
{
    public string FloorName = "Outer Gates";

    [Tooltip("Scales enemy max HP and attack damage on this floor")]
    [Min(0.1f)] public float DifficultyMultiplier = 1f;

    [Header("Ambush")]
    [Tooltip("Chance of the coin-flip ambush on entering a Combat, Elite or Shop room. Set 0 on the first floor.")]
    [Range(0f, 1f)] public float AmbushChance = 0.1f;
    [Tooltip("Rooms supplying this floor's ambush elites and enemies (needs an Elite Pool). Empty = RoomSystem's AmbushRoom.")]
    public RoomDataSO[] AmbushRooms;

    [Header("Map (leave empty to keep the MapGenerator's own values)")]
    public MapSectionConfigSO[] Sections;
    public RoomDataSO MidBossRoom;
    public RoomDataSO BossRoom;

    [Tooltip("Optional. Replaces the generated map with a straight line of these rooms (the boss still follows), with no mid-boss.")]
    public MapNodeType[] FixedLayout;
}
