using UnityEngine;

[CreateAssetMenu(fileName = "SynergyEffect_", menuName = "SlotGame/Synergy/SynergyEffect")]
public class SynergyEffect : ScriptableObject
{
    [Header("Editor Description")]
    public string Description;

    public SynergyEffectType Type;

    [Header("Damage")]
    public int FlatDamageBonus;
    public float PercentDamageBonus;
    public int AdditionalHits;

    [Header("Effect Application")]
    public EffectDataSO EffectData;
    public int DurationOverride;

    [Header("Heal")]
    public int HealAmount;

    [Header("Percent of the attacker's max HP (HealSelfPercent / DamageSelfPercent)")]
    [Range(0f, 1f)] public float PercentMaxHP;

    [Header("GrantModifier: acts as if this modifier was also rolled")]
    public ModifierSymbol ModifierData;

    [Header("ExtraElementStacks: total applications of the element effect per hit")]
    public int Stacks;

    [Header("ElementChanceBonus / LifestealBonus: added amount (0.25 = +25%)")]
    public float Amount;

    [Header("Targeting")]
    public bool AffectsAllEnemies;
}