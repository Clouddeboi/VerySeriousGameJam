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

    public void PresentChoices(int goldEarned, Action onComplete)
    {
        var choices = GenerateChoices();
        ChoiceUI.Show(choices, goldEarned, reward =>
        {
            if (!reward.NeedsTarget)
            {
                ApplyReward(reward);
                onComplete?.Invoke();
                return;
            }

            // Backing out of the picker returns to the choices without applying anything
            ChooseTarget(reward, member =>
            {
                ApplyReward(reward, member);
                onComplete?.Invoke();
            }, ChoiceUI.Reopen);
        }, () =>
        {
            Debug.Log("[Reward] Skipped.");
            onComplete?.Invoke();
        });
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