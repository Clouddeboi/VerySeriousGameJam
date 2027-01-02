using System.Collections.Generic;
using UnityEngine;

public class RoomSystem : MonoBehaviour
{
    public CombatStateMachine Combat;
    public RewardSystem Rewards;
    public ShopSystem Shop;
    public EnemySpawner Spawner;
    public RoomLayoutController LayoutController;
    public TransitionController Transition;
    public RecruitmentUI Recruitment;
    public SacrificeUI Sacrifice;
    public BlessingUI Blessing;

    [Header("Dungeon Ambush")]
    [Tooltip("Chance on entering a Combat, Elite or Shop room that the player must call a coin flip.")]
    [Range(0f, 1f)] public float AmbushChance = 0.1f;
    [Tooltip("Optional. Supplies the elite and regular enemy pools (and layout) for ambushes. Empty = use the room being entered, which then needs an Elite Pool.")]
    public RoomDataSO AmbushRoom;
    public AmbushUI Ambush;

    public System.Action OnRoomComplete;
    private System.Action pendingRoomComplete;
    private RoomType currentRoomType;
    private bool goldAwarded;

    public static int GoldForRoom(RoomType type) => type switch
    {
        RoomType.Combat => 10,
        RoomType.Elite => 20,
        RoomType.MiniBoss => 30,
        RoomType.Boss => 50,
        _ => 0
    };

    private void Awake()
    {
        if (Recruitment == null)
            Recruitment = FindFirstObjectByType<RecruitmentUI>(FindObjectsInactive.Include);
        if (Sacrifice == null)
            Sacrifice = FindFirstObjectByType<SacrificeUI>(FindObjectsInactive.Include);
        if (Blessing == null)
            Blessing = FindFirstObjectByType<BlessingUI>(FindObjectsInactive.Include);
        if (Ambush == null)
            Ambush = FindFirstObjectByType<AmbushUI>(FindObjectsInactive.Include);
    }

    private RoomDataSO AmbushSource(RoomDataSO room)
    {
        var floor = RunState.Current.FloorConfig;
        if (floor != null && floor.AmbushRooms != null && floor.AmbushRooms.Length > 0)
        {
            var valid = new System.Collections.Generic.List<RoomDataSO>();
            foreach (var r in floor.AmbushRooms)
                if (r != null && r.ElitePool != null && r.ElitePool.Length > 0) valid.Add(r);
            if (valid.Count > 0) return valid[Random.Range(0, valid.Count)];
        }

        var source = AmbushRoom != null ? AmbushRoom : room;
        return source.ElitePool != null && source.ElitePool.Length > 0 ? source : null;
    }

    private bool RollsAmbush(RoomDataSO room)
    {
        var floor = RunState.Current.FloorConfig;
        float chance = (floor != null ? floor.AmbushChance : AmbushChance) * ItemEffects.AmbushChanceMultiplier();
        bool eligible = room.Type == RoomType.Combat || room.Type == RoomType.Elite || room.Type == RoomType.Shop;
        return eligible && Ambush != null && chance > 0f && AmbushSource(room) != null && Random.value < chance;
    }

    // One elite plus three regular enemies, then the original room carries on
    private void StartAmbush(RoomDataSO room, System.Action continueRoom)
    {
        var ambushRoom = Instantiate(chosenAmbush != null ? chosenAmbush : AmbushSource(room));
        ambushRoom.Type = RoomType.Elite;
        ambushRoom.BossCount = 0;
        ambushRoom.EliteCount = 1;
        ambushRoom.EnemyCount = 3;
        if (ambushRoom.PossibleEnemies == null || ambushRoom.PossibleEnemies.Length == 0)
            ambushRoom.PossibleEnemies = room.PossibleEnemies;

        currentRoomType = RoomType.Elite;
        goldAwarded = false;
        LayoutController.ApplyLayout(ambushRoom.Layout != null ? ambushRoom.Layout : room.Layout);
        pendingRoomComplete = () =>
        {
            currentRoomType = room.Type;
            goldAwarded = false;
            LayoutController.ApplyLayout(room.Layout);
            continueRoom();
        };
        Combat.StartCombat(Spawner.SpawnForRoom(ambushRoom));
    }

    public void EnterRoom(RoomDataSO room, System.Action onComplete, System.Action onCovered = null)
    {
        currentRoomType = room.Type;
        goldAwarded = false;
        Transition.PlayTransition(() =>
        {
            onCovered?.Invoke();
            if (room.Type == RoomType.Recruitment || room.Type == RoomType.Sacrifice || room.Type == RoomType.Blessing) LayoutController.HideForOverlay();
            else LayoutController.ApplyLayout(room.Layout);
            AudioManager.Instance.PlayEnterRoom();
            ItemEffects.OnRoomEnter(Combat.BuffDebuff);
            PlayMusicFor(room);

            if (RollsAmbush(room))
            {
                chosenAmbush = AmbushSource(room);
                Ambush.Open(won =>
                {
                    if (won) { ItemEffects.OnAmbushAvoided(); PlayMusicFor(room); RunRoom(room, onComplete); }
                    else StartAmbush(room, () => { PlayMusicFor(room); RunRoom(room, onComplete); });
                });
                if (chosenAmbush.Music != null) AudioManager.Instance.PlayRoomMusic(chosenAmbush.Music);
            }
            else
                RunRoom(room, onComplete);
        });
    }

    private RoomDataSO chosenAmbush;

    private void PlayMusicFor(RoomDataSO room)
    {
        if (room.Music != null) AudioManager.Instance.PlayRoomMusic(room.Music);
        else if (room.Type == RoomType.Boss) AudioManager.Instance.PlayBossMusic();
        else AudioManager.Instance.ResumePlaylist();
    }

    private void RunRoom(RoomDataSO room, System.Action onComplete)
    {
        var type = room.Type;
        var inner = onComplete;
        onComplete = () => { Journal.DiscoverRoom(type); ItemEffects.OnRoomCompleted(); inner?.Invoke(); };
        {
            if (room.Type == RoomType.Combat || room.Type == RoomType.Elite
                || room.Type == RoomType.MiniBoss || room.Type == RoomType.Boss)
            {
                var enemies = Spawner.SpawnForRoom(room);
                Combat.StartCombat(enemies);
                pendingRoomComplete = onComplete;
            }
            else if (room.Type == RoomType.Recruitment)
            {
                if (Recruitment != null) Recruitment.Open(Rewards.Currency, () => onComplete?.Invoke());
                else { Debug.LogError("[Recruitment] UI not built. Run Tools > UI > Recruitment > Build in the Game scene."); onComplete?.Invoke(); }
            }
            else if (room.Type == RoomType.Sacrifice)
            {
                if (Sacrifice != null) Sacrifice.Open(() => onComplete?.Invoke());
                else { Debug.LogError("[Sacrifice] UI not built. Run Tools > UI > Option Rooms > Build in the Game scene."); onComplete?.Invoke(); }
            }
            else if (room.Type == RoomType.Blessing)
            {
                if (Blessing != null) Blessing.Open(() => onComplete?.Invoke());
                else { Debug.LogError("[Blessing] UI not built. Run Tools > UI > Option Rooms > Build in the Game scene."); onComplete?.Invoke(); }
            }
            else if (room.Type == RoomType.BlackMarket)
            {
                Shop.OpenBlackMarket(() => onComplete?.Invoke());
            }
            else if (room.Type == RoomType.Shop)
            {
                Shop.OpenShop(() => onComplete?.Invoke());
            }
            else
            {
                onComplete?.Invoke();
            }
        }
    }

    public void OnCombatVictory()
    {
        int gold = 0;
        if (!goldAwarded)
        {
            goldAwarded = true;
            gold = GoldForRoom(currentRoomType);
            if (gold > 0) gold = Rewards.Currency.AddGold(gold);
        }

        RewardRain.Play();
        AudioManager.Instance?.PlayVictory();
        Rewards.PresentChoices(gold, () =>
        {
            RewardRain.Stop();
            var done = pendingRoomComplete;
            pendingRoomComplete = null;
            done?.Invoke();
        }, currentRoomType == RoomType.Elite || currentRoomType == RoomType.MiniBoss || currentRoomType == RoomType.Boss);
    }

}