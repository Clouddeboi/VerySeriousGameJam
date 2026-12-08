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
            Recruitment = new GameObject("RecruitmentUI").AddComponent<RecruitmentUI>();
        if (Sacrifice == null)
            Sacrifice = new GameObject("SacrificeUI").AddComponent<SacrificeUI>();
        if (Blessing == null)
            Blessing = new GameObject("BlessingUI").AddComponent<BlessingUI>();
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
            if (room.Type == RoomType.Boss) AudioManager.Instance.PlayBossMusic();
            else AudioManager.Instance.ResumePlaylist();

            if (room.Type == RoomType.Combat || room.Type == RoomType.Elite
                || room.Type == RoomType.MiniBoss || room.Type == RoomType.Boss)
            {
                var enemies = Spawner.SpawnForRoom(room);
                Combat.StartCombat(enemies);
                pendingRoomComplete = onComplete;
            }
            else if (room.Type == RoomType.Recruitment)
            {
                Recruitment.Open(() => onComplete?.Invoke());
            }
            else if (room.Type == RoomType.Sacrifice)
            {
                Sacrifice.Open(() => onComplete?.Invoke());
            }
            else if (room.Type == RoomType.Blessing)
            {
                Blessing.Open(() => onComplete?.Invoke());
            }
            else if (room.Type == RoomType.Shop)
            {
                Shop.OpenShop(() => onComplete?.Invoke());
            }
            else
            {
                onComplete?.Invoke();
            }
        });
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

        Rewards.PresentChoices(gold, () =>
        {
            pendingRoomComplete?.Invoke();
            pendingRoomComplete = null;
        }, currentRoomType == RoomType.Elite || currentRoomType == RoomType.MiniBoss || currentRoomType == RoomType.Boss);
    }

}