using UnityEngine;

[CreateAssetMenu(fileName = "Modifier_", menuName = "SlotGame/Symbols/Modifier")]
public class ModifierSymbol : ScriptableObject
{
    public string DisplayName;
    public Sprite Icon;

    [Header("Base Damage Behavior")]
    public float DamageMultiplier = 1f;
    public bool IsCrit = false;
    public float CritMultiplier = 1.5f;
    public int OverrideDamage = 0;

    [Header("Hit Count Behavior")]
    public int HitCountOverride = 0;
    public float HitDamageMultiplier = 1f;

    [Header("Special Behaviors")]
    [Tooltip("Attack deals no damage and applies no element effect")]
    public bool Misses = false;
    [Tooltip("Kills the target outright (unless the enemy is flagged ImmuneToOneShot)")]
    public bool OneShot = false;
    [Tooltip("Fraction of damage dealt that heals the attacker (0.3 = 30%)")]
    [Range(0f, 1f)] public float LifestealPercent = 0f;
    [Tooltip("Hits every other enemy as well")]
    public bool Spreads = false;
    [Tooltip("Damage other enemies take from a spread hit, as a fraction of the hit")]
    [Range(0f, 1f)] public float SpreadDamagePercent = 0.5f;

    [Header("Self Effects (applied once per attack, not per hit)")]
    public float SelfDamagePercent = 0f;
    public EffectDataSO SelfAppliedEffect;

    [Tooltip("Rolling this modifier counts as 'rolling Confusion' for passives")]
    public bool IsConfusion = false;

    [Tooltip("Marks a Heal attack (Golden Seed boosts it). Pair with Lifesteal Percent so it heals from the damage dealt")]
    public bool IsHeal = false;
}