using UnityEngine;

[CreateAssetMenu(fileName = "PassiveEffect_", menuName = "SlotGame/Party/PassiveEffect")]
public class PassiveEffect : ScriptableObject
{
    public string Description;
    public PassiveEffectType Type;

    [Header("Buff / Debuff Application")]
    public EffectDataSO EffectData;
    public int DurationOverride;

    [Header("Damage Bonus")]
    public int FlatDamageBonus;
    public float PercentDamageBonus;

    [Header("Heal")]
    public int HealAmount;
    [Tooltip("Heal as a fraction of the target's max HP (0.2 = 20%)")]
    [Range(0f, 1f)] public float HealPercentMaxHP;

    [Header("Grant Random Passive")]
    [Tooltip("Passives the owner can randomly gain for the battle")]
    public PassiveSO[] RandomPool;

    [Header("Gold")]
    [Tooltip("Extra gold from all sources while the owner is in the party (0.1 = +10%)")]
    public float GoldGainPercent;

    [Header("Additional Effect Stacks")]
    public int AdditionalStacks;

    [Header("Bone Pile Revive (BonePileRevive)")]
    [Tooltip("Full party rounds spent as a bone pile. HealPercentMaxHP is the HP restored on return; EffectData is applied on return.")]
    public int ReviveRounds = 3;

    [Header("Beast Form (BeastForm)")]
    [Tooltip("Rounds spent as the beast; the human round before each transformation is one round")]
    public int FormRounds = 2;
    [Tooltip("Max HP (and current HP) multiplier while transformed")]
    public float FormHPMultiplier = 2f;
    [Tooltip("Buffs applied for the whole form. EffectData is the debuff applied when it ends.")]
    public EffectDataSO[] FormEffects;

    [Header("Element Buff / Debuff (ElementBuffDebuff)")]
    [Tooltip("Per rolled element: buff for a random ally, debuff for the hit enemy. Confusion swaps the targets.")]
    public ElementEffectEntry[] ElementTable;
}

[System.Serializable]
public class ElementEffectEntry
{
    public ElementType Element;
    public EffectDataSO Buff;
    public int BuffDuration;
    public EffectDataSO Debuff;
    public int DebuffDuration;
}