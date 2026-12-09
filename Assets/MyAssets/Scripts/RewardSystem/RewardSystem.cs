using System;
using System.Collections.Generic;
using UnityEngine;

public class RewardSystem : MonoBehaviour
{
    public RewardData[] RewardPool;
    public CurrencySystem Currency;
    //public Health PlayerHealth;
    public SlotMachineSystem SlotMachine;
    public RewardChoiceUI ChoiceUI;

    private readonly RewardTargetPicker targetPicker = new RewardTargetPicker();

    public void ChooseTarget(RewardData reward, Action<PartyMember> picked, Action cancelled = null)
        => targetPicker.Open(reward, picked, cancelled);

    public void ChooseTarget(string rewardName, Action<PartyMember> picked, Action cancelled, Func<PartyMember, bool> canReceive, bool deadOnly = false)
        => targetPicker.Open(rewardName, picked, cancelled, canReceive, deadOnly);

    public List<RewardData> GenerateChoices(int count = 3)
    {
        var pool = new List<RewardData>(RewardPool);
        var choices = new List<RewardData>();

        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            choices.Add(pool[index]);
            pool.RemoveAt(index);
        }

        return choices;
    }

    public void PresentChoices(int goldEarned, Action onComplete, bool offerItem = false)
    {
        // Elite, MiniBoss and Boss rooms follow the normal reward with a separate unique item choice
        Action finish = !offerItem ? onComplete : () => PresentItems(onComplete);

        var choices = GenerateChoices();
        ChoiceUI.Show(choices, goldEarned, reward =>
        {
            if (!reward.NeedsTarget)
            {
                ApplyReward(reward);
                finish?.Invoke();
                return;
            }

            // Backing out of the picker returns to the choices without applying anything
            ChooseTarget(reward, member =>
            {
                ApplyReward(reward, member);
                finish?.Invoke();
            }, ChoiceUI.Reopen);
        }, () =>
        {
            Debug.Log("[Reward] Skipped.");
            finish?.Invoke();
        });
    }

    // ---------- Unique items ----------

    [Header("Unique items")]
    public UniqueItemSO[] ItemPool;
    public int ItemChoiceCount = 3;

    // Placeholder floor weights (Common, Rare, Epic, Legendary, Mythical) following the GDD's description:
    // floor 1 mostly Common/Rare with rare Legendary, no Mythical before floor 2, floor 3 mostly Rare/Epic.
    // Floors beyond the last row use the last row. Tune these numbers freely.
    public float[][] ItemRarityWeightsByFloor =
    {
        new[] { 55f, 35f, 8f, 2f, 0f },
        new[] { 30f, 40f, 22f, 6f, 2f },
        new[] { 10f, 35f, 40f, 12f, 3f },
    };

    public void PresentItems(Action onComplete)
    {
        var items = GenerateItemChoices(ItemChoiceCount);
        if (items.Count == 0) { onComplete?.Invoke(); return; }

        ChoiceUI.ShowItems(items, item =>
        {
            ChooseTarget(item.ItemName, member =>
            {
                ItemEffects.Add(member.Data, item, SlotMachine);
                ItemEffects.RefreshMaxHP(member);
                Debug.Log($"[Reward] {item.ItemName} -> {member.Data.CharacterName}");
                onComplete?.Invoke();
            }, ChoiceUI.Reopen, member => ItemEffects.CanAdd(member.Data, item));
        }, () =>
        {
            Debug.Log("[Reward] Item skipped.");
            onComplete?.Invoke();
        });
    }

    // Weighted by rarity for the current floor; an item is only offered if a living member can take it
    public List<UniqueItemSO> GenerateItemChoices(int count)
    {
        var result = new List<UniqueItemSO>();
        if (ItemPool == null) return result;

        int floor = Mathf.Max(1, RunState.Current.Floor);
        var weights = ItemRarityWeightsByFloor[Mathf.Min(floor, ItemRarityWeightsByFloor.Length) - 1];

        var candidates = new List<UniqueItemSO>();
        foreach (var item in ItemPool)
            if (item != null && weights[(int)item.Rarity] > 0f && AnyLivingMemberCanTake(item)) candidates.Add(item);

        while (result.Count < count && candidates.Count > 0)
        {
            float total = 0f;
            foreach (var c in candidates) total += weights[(int)c.Rarity];
            float roll = UnityEngine.Random.value * total;

            int pick = candidates.Count - 1;
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= weights[(int)candidates[i].Rarity];
                if (roll <= 0f) { pick = i; break; }
            }
            result.Add(candidates[pick]);
            candidates.RemoveAt(pick);
        }
        return result;
    }

    public static bool AnyLivingMemberCanTake(UniqueItemSO item)
    {
        foreach (var m in PartyManager.Instance.ActiveMembers)
            if (m != null && !m.Health.IsDead && ItemEffects.CanAdd(m.Data, item)) return true;
        return false;
    }

    public void ApplyReward(RewardData reward, PartyMember target = null)
    {
        switch (reward.Type)
        {
            case RewardType.Gold:
                Currency.AddGold(reward.GoldAmount);
                break;

            case RewardType.Heal:
                var healTarget = target != null ? target : PartyManager.Instance.GetLowestHPMember();
                if (healTarget != null)
                {
                    healTarget.Health.Heal(reward.HealAmount);
                    Debug.Log($"[Reward] Healed {healTarget.Data.CharacterName} " +
                        $"for {reward.HealAmount}");
                }
                break;

            case RewardType.Item:
                if (target != null && reward.Item != null)
                {
                    ItemEffects.Add(target.Data, reward.Item, SlotMachine);
                    ItemEffects.RefreshMaxHP(target);
                }
                break;

            case RewardType.Revive:
                PartyManager.Instance.Revive(target);
                break;

            case RewardType.WeightAdjustment:
                var character = target != null ? target.Data : null;
                if (reward.TargetElement != null)
                    SlotMachine.AdjustElementWeight(reward.TargetElement, reward.WeightDelta, character);
                else if (reward.TargetModifier != null)
                    SlotMachine.AdjustModifierWeight(reward.TargetModifier, reward.WeightDelta, character);
                else if (reward.TargetWeapon != null)
                    SlotMachine.AdjustWeaponWeight(reward.TargetWeapon, reward.WeightDelta, character);
                break;
        }
        Debug.Log($"[Reward] Applied: {reward.DisplayName}");
    }
}