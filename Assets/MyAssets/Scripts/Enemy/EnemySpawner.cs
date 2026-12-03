using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject EnemyPrefab;
    public Transform EnemyContainer;
    public CombatStateMachine Combat;
    public BuffDebuffSystem BuffDebuff;
    public CameraShake CameraShake;
    public FloatingTextSpawner TextSpawner;

    public float DiamondHorizontalOffset = 1.5f;
    public float DiamondVerticalOffset = 1.0f;
    public float HorizontalSpacing = 2.5f;

    private List<EnemyAI> spawned = new List<EnemyAI>();

    public List<EnemyAI> SpawnForRoom(RoomDataSO room)
    {
        ClearCurrent();

        // Bosses first so they take the front slot, then elites, then regular enemies, max 4 total
        var picks = new List<EnemyData>();
        var tiers = new List<EnemyTier>();
        AddPicks(picks, tiers, room.BossPool, room.BossCount, EnemyTier.Boss);
        AddPicks(picks, tiers, room.ElitePool, room.EliteCount, EnemyTier.Elite);
        AddPicks(picks, tiers, room.PossibleEnemies, room.EnemyCount, EnemyTier.Normal);
        if (picks.Count > 4)
        {
            picks.RemoveRange(4, picks.Count - 4);
            tiers.RemoveRange(4, tiers.Count - 4);
        }

        int count = picks.Count;
        if (count == 0) return spawned;
        var positions = GetLayoutPositions(count);

        for (int i = 0; i < count; i++)
        {
            EnemyData data = picks[i];

            GameObject go = Instantiate(EnemyPrefab, EnemyContainer);
            go.transform.localPosition = positions[i];
            go.transform.localScale = Vector3.one;

            EnemyAI ai = go.GetComponent<EnemyAI>();
            ai.Health.TextSpawner = TextSpawner;
            ai.Initialize(data, CameraShake, data.Tier != EnemyTier.Normal ? data.Tier : tiers[i]);
            ai.InitializeStatusVisual(BuffDebuff);

            EnemyClickTarget clickTarget = go.GetComponent<EnemyClickTarget>();
            clickTarget.Enemy = ai;
            clickTarget.Combat = Combat;

            spawned.Add(ai);
        }

        return spawned;
    }

    private static void AddPicks(List<EnemyData> picks, List<EnemyTier> tiers, EnemyData[] pool, int count, EnemyTier tier)
    {
        if (pool == null || pool.Length == 0) return;
        for (int i = 0; i < count; i++)
        {
            picks.Add(pool[Random.Range(0, pool.Length)]);
            tiers.Add(tier);
        }
    }

    private List<Vector3> GetLayoutPositions(int count)
    {
        switch (count)
        {
            case 1: return new List<Vector3> { Vector3.zero };
            case 2: return new List<Vector3>
            {
                new Vector3(-DiamondHorizontalOffset, 0f, 0f),
                new Vector3(DiamondHorizontalOffset, 0f, 0f)
            };
            case 3: return new List<Vector3>
            {
                new Vector3(0f, DiamondVerticalOffset, 0f),
                new Vector3(-DiamondHorizontalOffset, -DiamondVerticalOffset, 0f),
                new Vector3(DiamondHorizontalOffset, -DiamondVerticalOffset, 0f)
            };
            case 4: return new List<Vector3>
            {
                new Vector3(0f, DiamondVerticalOffset, 0f),
                new Vector3(-DiamondHorizontalOffset, 0f, 0f),
                new Vector3(DiamondHorizontalOffset, 0f, 0f),
                new Vector3(0f, -DiamondVerticalOffset, 0f)
            };
            default:
                var fallback = new List<Vector3>();
                float startX = -(count - 1) * HorizontalSpacing / 2f;
                for (int i = 0; i < count; i++)
                    fallback.Add(new Vector3(startX + i * HorizontalSpacing, 0f, 0f));
                return fallback;
        }
    }

    public void ClearCurrent()
    {
        foreach (var e in spawned)
            if (e != null) Destroy(e.gameObject);
        spawned.Clear();
    }

    public void RemoveDead(EnemyAI enemy) => spawned.Remove(enemy);
}