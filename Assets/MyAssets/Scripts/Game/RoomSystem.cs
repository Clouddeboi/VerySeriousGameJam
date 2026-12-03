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

    public System.Action OnRoomComplete;
    private System.Action pendingRoomComplete;

    private void Awake()
    {
        if (Recruitment == null)
            Recruitment = new GameObject("RecruitmentUI").AddComponent<RecruitmentUI>();
    }

    public void EnterRoom(RoomDataSO room, System.Action onComplete, System.Action onCovered = null)
    {
        Transition.PlayTransition(() =>
        {
            onCovered?.Invoke();
            if (room.Type == RoomType.Recruitment) LayoutController.HideForOverlay();
            else LayoutController.ApplyLayout(room.Layout);
            AudioManager.Instance.PlayEnterRoom();
            if (room.Type == RoomType.Boss) AudioManager.Instance.PlayBossMusic();
            else AudioManager.Instance.ResumePlaylist();

            if (room.Type == RoomType.Combat || room.Type == RoomType.Elite || room.Type == RoomType.Boss)
            {
                var enemies = Spawner.SpawnForRoom(room);
                Combat.StartCombat(enemies);
                pendingRoomComplete = onComplete;
            }
            else if (room.Type == RoomType.Recruitment)
            {
                Recruitment.Open(() => onComplete?.Invoke());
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
        Rewards.PresentChoices(() =>
        {
            pendingRoomComplete?.Invoke();
            pendingRoomComplete = null;
        });
    }

}