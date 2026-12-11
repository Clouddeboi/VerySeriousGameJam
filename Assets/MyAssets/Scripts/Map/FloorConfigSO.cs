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

    [Header("Item odds")]
    [Tooltip("Relative weights for item rarity on this floor: Common, Rare, Epic, Legendary, Mythical. Leave empty to use RewardSystem's defaults.")]
    public float[] ItemRarityWeights;

    [Header("Audio")]
    [Tooltip("Background music for this floor, shuffled. Restarts when the floor begins. Empty = AudioManager's default tracks.")]
    public AudioClip[] Playlist;

    [Header("Map (leave empty to keep the MapGenerator's own values)")]
    public MapSectionConfigSO[] Sections;
    public RoomDataSO MidBossRoom;
    public RoomDataSO BossRoom;

    [Tooltip("Optional. Replaces the generated map with a straight line of these rooms (the boss still follows), with no mid-boss.")]
    public MapNodeType[] FixedLayout;

    [Header("Rule-based layout (used when Use Rules is on and there is no Fixed Layout)")]
    public FloorRules Rules = new FloorRules();
}

// Describes a floor as: start rows -> mid boss -> parallel lanes -> elite funnel -> boss.
// Combat/Elite/Shop weights and room pools come from the first section.
[System.Serializable]
public class FloorRules
{
    public bool UseRules = false;

    [Header("Before the mid boss")]
    [Min(1)] public int StartRows = 3;
    [Min(1)] public int PreMidLayers = 7;
    [Tooltip("The first N columns are always regular combat")]
    [Min(0)] public int ForcedCombatColumns = 2;
    [Tooltip("The column after the forced combats: this chance of Elite, otherwise Shop")]
    [Range(0f, 1f)] public float ThirdColumnEliteChance = 0.75f;
    [Tooltip("1-based column holding the first recruitment room (0 = none)")]
    [Min(0)] public int RecruitmentColumn = 4;
    [Tooltip("Single elite rooms every path must clear just before the final boss")]
    [Min(0)] public int FunnelElites = 2;

    [Header("After the mid boss (separate lanes that never connect, merging into the elite funnel before the boss)")]
    [Min(1)] public int PostMidLanes = 3;
    [Min(1)] public int PostMidLayers = 4;
    [Min(0)] public int RecruitmentAfterMidBoss = 1;
    [Min(0)] public int SacrificeRooms = 1;
    [Min(0)] public int BlessingRooms = 1;
    [Min(0)] public int BlackMarketRooms = 1;
}
