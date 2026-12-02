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

    [Header("Additional Effect Stacks")]
    public int AdditionalStacks;
}