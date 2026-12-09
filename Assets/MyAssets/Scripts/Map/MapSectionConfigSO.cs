using UnityEngine;

[CreateAssetMenu(fileName = "MapSection_", menuName = "SlotGame/Map/MapSectionConfig")]
public class MapSectionConfigSO : ScriptableObject
{
    public string SectionName;

    [Header("Layout")]
    [Range(1, 10)] public int LayerCount = 4;
    [Range(1, 5)] public int MinNodesPerLayer = 2;
    [Range(1, 5)] public int MaxNodesPerLayer = 3;

    [Header("Room Pools — rooms this section can contain")]
    public RoomDataSO[] CombatRooms;
    public RoomDataSO[] EliteRooms;
    public RoomDataSO[] ShopRooms;
    [Tooltip("Optional. Recruitment rooms need no data, so a default room is used when empty.")]
    public RoomDataSO[] RecruitmentRooms;

    [Header("Node Type Weights (Boss excluded — handled separately)")]
    public float CombatWeight = 70f;
    public float EliteWeight = 15f;
    public float ShopWeight = 15f;
    public float RecruitmentWeight = 10f;
    [Tooltip("Only used in the final section of a floor (just before the boss), so sacrifices never appear early.")]
    public float SacrificeWeight = 10f;
    [Tooltip("Final section only, and at most one Blessing Altar per floor.")]
    public float BlessingWeight = 10f;
    [Tooltip("Final section only, at most one Black Market per floor. Uses a Shop room's layout.")]
    public float BlackMarketWeight = 10f;
}