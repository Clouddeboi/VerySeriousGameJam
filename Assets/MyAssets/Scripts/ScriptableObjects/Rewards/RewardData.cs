using UnityEngine;

public enum RewardType { Gold, WeightAdjustment, Heal, Item, Revive }

// Party = applies to everyone. Character = the player picks one recipient.
public enum RewardScope { Character, Party }

[CreateAssetMenu(fileName = "Reward_", menuName = "SlotGame/Reward/RewardData")]
public class RewardData : ScriptableObject
{
    public string DisplayName;
    public RewardType Type;
    public Sprite Icon;

    [Tooltip("Gold is always party-wide. Everything else defaults to Character, so the player chooses who gets it.")]
    public RewardScope Scope = RewardScope.Character;

    public bool NeedsTarget => Type != RewardType.Gold && Scope == RewardScope.Character;

    [Header("Gold")]
    public int GoldAmount;

    [Header("Weight Adjustment")]
    public WeaponSymbol TargetWeapon;
    public ElementSymbol TargetElement;
    public ModifierSymbol TargetModifier;
    public float WeightDelta;

    [Header("Heal")]
    public int HealAmount;

    [Header("Item (Black Market stock; Revive needs no data)")]
    public UniqueItemSO Item;
}