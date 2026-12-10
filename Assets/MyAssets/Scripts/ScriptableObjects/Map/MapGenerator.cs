using System.Collections.Generic;
using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    public MapSectionConfigSO[] Sections;
    public RoomDataSO BossRoom;
    public RoomDataSO MidBossRoom;

    private MapNodeType[] fixedLayout;

    // Replaces the generator's sections and bosses with the floor's (only the ones the floor defines)
    public void ApplyFloor(FloorConfigSO floor)
    {
        fixedLayout = floor != null ? floor.FixedLayout : null;
        if (floor == null) return;
        if (floor.Sections != null && floor.Sections.Length > 0) Sections = floor.Sections;
        if (floor.MidBossRoom != null) MidBossRoom = floor.MidBossRoom;
        if (floor.BossRoom != null) BossRoom = floor.BossRoom;
    }

    // A straight line of single nodes followed by the boss (used for the tutorial floor)
    private List<List<MapNode>> GenerateFixedMap(out MapNode bossNodeRef)
    {
        var allLayers = new List<List<MapNode>>();
        MapNode previous = null;

        for (int i = 0; i < fixedLayout.Length; i++)
        {
            var node = new MapNode
            {
                Id = $"node_fixed_{i}",
                Type = fixedLayout[i],
                SectionIndex = 0,
                LayerIndex = i,
                Position = new Vector2(i, 0f)
            };
            node.Room = PickRoom(Sections[0], node.Type);
            Link(previous, node);
            allLayers.Add(new List<MapNode> { node });
            previous = node;
        }

        var boss = new MapNode
        {
            Id = "node_boss",
            Type = MapNodeType.Boss,
            Room = BossRoom,
            SectionIndex = 0,
            LayerIndex = fixedLayout.Length,
            Position = new Vector2(fixedLayout.Length, 0f)
        };
        Link(previous, boss);
        allLayers.Add(new List<MapNode> { boss });

        allLayers[0][0].IsAvailable = true;
        bossNodeRef = boss;
        return allLayers;
    }

    private static void Link(MapNode from, MapNode to)
    {
        if (from == null) return;
        from.NextNodes.Add(to);
        to.PreviousNodes.Add(from);
    }

    public List<List<MapNode>> GenerateMap(out MapNode startNodeRef, out MapNode bossNodeRef)
    {
        startNodeRef = null;
        blessingPlaced = false;
        marketPlaced = false;
        if (fixedLayout != null && fixedLayout.Length > 0)
            return GenerateFixedMap(out bossNodeRef);

        var allLayers = new List<List<MapNode>>();
        MapNode previousLayerNodesRoot = null;
        List<MapNode> previousLayer = null;

        int globalLayerIndex = 0;

        for (int sectionIndex = 0; sectionIndex < Sections.Length; sectionIndex++)
        {
            var section = Sections[sectionIndex];

            for (int layer = 0; layer < section.LayerCount; layer++)
            {
                int nodeCount = Random.Range(section.MinNodesPerLayer, section.MaxNodesPerLayer + 1);
                var currentLayer = new List<MapNode>();

                for (int i = 0; i < nodeCount; i++)
                {
                    var node = new MapNode
                    {
                        Id = $"node_{sectionIndex}_{layer}_{i}",
                        Type = PickNodeType(section, sectionIndex == Sections.Length - 1),
                        SectionIndex = sectionIndex,
                        LayerIndex = globalLayerIndex,
                        Position = new Vector2(globalLayerIndex, i - (nodeCount - 1) / 2f) // simple grid layout, refine visually later
                    };
                    node.Room = PickRoom(section, node.Type);
                    currentLayer.Add(node);
                }

                if (previousLayer != null)
                    ConnectLayers(previousLayer, currentLayer);

                allLayers.Add(currentLayer);
                previousLayer = currentLayer;
                globalLayerIndex++;
            }

            // A single mid boss node closes the middle section, so every later path passes through it
            if (MidBossRoom != null && sectionIndex == (Sections.Length - 1) / 2 && sectionIndex < Sections.Length - 1)
            {
                var midBoss = new MapNode
                {
                    Id = "node_midboss",
                    Type = MapNodeType.MidBoss,
                    Room = MidBossRoom,
                    SectionIndex = sectionIndex,
                    LayerIndex = globalLayerIndex,
                    Position = new Vector2(globalLayerIndex, 0f)
                };
                var midLayer = new List<MapNode> { midBoss };
                ConnectLayers(previousLayer, midLayer);
                allLayers.Add(midLayer);
                previousLayer = midLayer;
                globalLayerIndex++;
            }
        }

        var bossNode = new MapNode
        {
            Id = "node_boss",
            Type = MapNodeType.Boss,
            Room = BossRoom,
            SectionIndex = Sections.Length - 1,
            LayerIndex = globalLayerIndex,
            Position = new Vector2(globalLayerIndex, 0f)
        };

        foreach (var node in previousLayer)
        {
            node.NextNodes.Add(bossNode);
            bossNode.PreviousNodes.Add(node);
        }

        allLayers.Add(new List<MapNode> { bossNode });

        foreach (var node in allLayers[0])
            node.IsAvailable = true;

        startNodeRef = null;
        bossNodeRef = bossNode;

        return allLayers;
    }

    private void ConnectLayers(List<MapNode> from, List<MapNode> to)
    {
        var reachedInTo = new HashSet<MapNode>();

        foreach (var fromNode in from)
        {
            int connectionCount = Random.Range(1, 3);
            connectionCount = Mathf.Min(connectionCount, to.Count);

            var shuffled = new List<MapNode>(to);
            Shuffle(shuffled);

            for (int i = 0; i < connectionCount; i++)
            {
                var target = shuffled[i];
                fromNode.NextNodes.Add(target);
                target.PreviousNodes.Add(fromNode);
                reachedInTo.Add(target);
            }
        }

        foreach (var toNode in to)
        {
            if (!reachedInTo.Contains(toNode))
            {
                var randomSource = from[Random.Range(0, from.Count)];
                randomSource.NextNodes.Add(toNode);
                toNode.PreviousNodes.Add(randomSource);
            }
        }
    }

    private bool blessingPlaced;
    private bool marketPlaced;

    private MapNodeType PickNodeType(MapSectionConfigSO section, bool finalSection)
    {
        float sacrifice = finalSection ? section.SacrificeWeight : 0f;
        float blessing = finalSection && !blessingPlaced ? section.BlessingWeight : 0f;
        float market = finalSection && !marketPlaced && HasShopLayout(section) ? section.BlackMarketWeight : 0f;
        float total = section.CombatWeight + section.EliteWeight + section.ShopWeight + section.RecruitmentWeight + sacrifice + blessing + market;
        float roll = Random.Range(0f, total);

        if (roll < section.CombatWeight) return MapNodeType.Combat;
        roll -= section.CombatWeight;

        if (roll < section.EliteWeight) return MapNodeType.Elite;
        roll -= section.EliteWeight;

        if (roll < section.ShopWeight) return MapNodeType.Shop;
        roll -= section.ShopWeight;

        if (roll < section.RecruitmentWeight) return MapNodeType.Recruitment;
        roll -= section.RecruitmentWeight;

        if (roll < sacrifice) return MapNodeType.Sacrifice;
        roll -= sacrifice;

        if (roll < blessing)
        {
            blessingPlaced = true;
            return MapNodeType.Blessing;
        }

        marketPlaced = true;
        return MapNodeType.BlackMarket;
    }

    private static bool HasShopLayout(MapSectionConfigSO s) => s.ShopRooms != null && s.ShopRooms.Length > 0;

    private RoomDataSO defaultRecruitmentRoom;
    private RoomDataSO defaultSacrificeRoom;
    private RoomDataSO defaultBlessingRoom;

    private RoomDataSO PickRoom(MapSectionConfigSO section, MapNodeType type)
    {
        if (type == MapNodeType.BlackMarket)
        {
            // Copy of a shop room so the layout is valid, but typed as a Black Market
            var room = Instantiate(section.ShopRooms[Random.Range(0, section.ShopRooms.Length)]);
            room.name = "Room_BlackMarket";
            room.Type = RoomType.BlackMarket;
            return room;
        }

        if (type == MapNodeType.Blessing)
        {
            if (defaultBlessingRoom == null)
            {
                defaultBlessingRoom = ScriptableObject.CreateInstance<RoomDataSO>();
                defaultBlessingRoom.name = "Room_Blessing_Default";
                defaultBlessingRoom.Type = RoomType.Blessing;
            }
            return defaultBlessingRoom;
        }

        if (type == MapNodeType.Sacrifice)
        {
            if (defaultSacrificeRoom == null)
            {
                defaultSacrificeRoom = ScriptableObject.CreateInstance<RoomDataSO>();
                defaultSacrificeRoom.name = "Room_Sacrifice_Default";
                defaultSacrificeRoom.Type = RoomType.Sacrifice;
            }
            return defaultSacrificeRoom;
        }

        if (type == MapNodeType.Recruitment)
        {
            if (section.RecruitmentRooms != null && section.RecruitmentRooms.Length > 0)
                return section.RecruitmentRooms[Random.Range(0, section.RecruitmentRooms.Length)];

            if (defaultRecruitmentRoom == null)
            {
                defaultRecruitmentRoom = ScriptableObject.CreateInstance<RoomDataSO>();
                defaultRecruitmentRoom.name = "Room_Recruitment_Default";
                defaultRecruitmentRoom.Type = RoomType.Recruitment;
            }
            return defaultRecruitmentRoom;
        }

        RoomDataSO[] pool = type switch
        {
            MapNodeType.Combat => section.CombatRooms,
            MapNodeType.Elite => section.EliteRooms,
            MapNodeType.Shop => section.ShopRooms,
            _ => null
        };

        if (pool == null || pool.Length == 0) return null;
        return pool[Random.Range(0, pool.Length)];
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}