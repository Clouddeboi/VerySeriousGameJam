using UnityEngine;

[System.Serializable]
public class EffectInteractionRule
{
    public EffectDataSO TargetEffect;
    public EffectInteractionType InteractionType;
}

[CreateAssetMenu(fileName = "Effect_", menuName = "SlotGame/Effects/EffectData")]
public class EffectDataSO : ScriptableObject
{
    [Header("Identity")]
    public string EffectId;
    public string DisplayName;
    public Sprite Icon;
    public EffectCategory Category;
    [Tooltip("Plays (SFX source) each time this buff/debuff is applied")]
    public AudioClip ApplySFX;
    public StackBehavior Stacking = StackBehavior.StackDuration;
    [Tooltip("Cap for StackCount stacking (0 = unlimited)")]
    public int MaxStacks = 0;

    [Header("Duration (0 = instant/interaction-only, never persists)")]
    public int DurationTurns = 1;

    [Header("Per-Turn Tick")]
    public bool TicksDamage = false;
    public int TickDamageAmount = 0;
    [Tooltip("Extra damage per tick as a fraction of the target's max HP (0.1 = 10%)")]
    [Range(0f, 1f)] public float TickPercentMaxHP = 0f;
    [Tooltip("Tick damage is multiplied by TickEscalationFactor for each turn the effect has been active (e.g. 5, 10, 20)")]
    public bool EscalatingTick = false;
    public float TickEscalationFactor = 2f;

    [Header("Cleansing / Immunity")]
    [Tooltip("Applying this removes all active debuffs from the target")]
    public bool CleansesDebuffsOnApply = false;
    [Tooltip("While active, the target cannot receive debuffs")]
    public bool BlocksDebuffs = false;

    [Header("Conditional Rules")]
    [Tooltip("This effect is not applied while the target has any of these (e.g. Burn blocked by Wet)")]
    public EffectDataSO[] BlockedByEffects;
    [Tooltip("When blocked, the blocking effect is removed (Wet is washed off by fire)")]
    public bool ConsumesBlockingEffect = false;
    [Tooltip("While active, damage taken from this element is multiplied (Wet + Lightning)")]
    public ElementType BonusDamageElement = ElementType.None;
    public float BonusDamageMultiplier = 1f;
    [Tooltip("While active, effects applied by this element land more often (Wet + Ice raises Freeze chance)")]
    public ElementType ChanceBoostElement = ElementType.None;
    [Range(0f, 1f)] public float ChanceBoostAmount = 0f;
    [Tooltip("Hit by BonusDamageElement also hits every other target that has this effect")]
    public bool SpreadsBonusDamageToSameEffect = false;

    [Header("Per-Turn Heal (exp. Regeneration)")]
    public int HealPerTurn = 0;
    [Tooltip("Extra heal per turn as a fraction of the target's max HP (0.15 = 15%)")]
    [Range(0f, 1f)] public float HealPercentMaxHP = 0f;

    [Header("Action Prevention (exp. Freeze)")]
    public bool PreventsAction = false;

    [Header("Taunt")]
    [Tooltip("While active, enemies must target this character if they can")]
    public bool Taunts = false;

    [Header("Incoming Damage Block (exp. Shield)")]
    public bool BlocksIncomingDamage = false;
    public bool OnlyBlocksEnemyAttacks = true;

    [Header("Outgoing Damage Multiplier (exp. Strength)")]
    public float OutgoingDamageMultiplier = 1f;

    [Header("Incoming Damage Multiplier (exp. Defense Up: 0.5 = half damage)")]
    public float IncomingDamageMultiplier = 1f;

    [Header("Damage Reflection (0.5 = reflect 50% of incoming damage to the attacker; independent of blocking)")]
    [Range(0f, 1f)] public float ReflectPercent = 0f;

    [Header("Interactions: resolved immediately on application")]
    public EffectInteractionRule[] Interactions;

    [Header("Stat effects (Greed, Knowledge, Soul Stack, Fire of the Forge, Defense Down, Beast Mode...)")]
    [Tooltip("Attack bonus per stack (0.06 = +6%), added together then multiplied into outgoing damage")]
    public float AttackPercentPerStack = 0f;
    [Tooltip("Defense stat bonus per stack (0.05 = +5%, negative = Defense loss)")]
    public float DefensePercentPerStack = 0f;
    [Tooltip("Reduces the target's Defense by this fraction (0.5 = -50%). Enemies take 1/(1-x) damage instead")]
    [Range(0f, 0.95f)] public float DefenseReductionPercent = 0f;
    [Tooltip("Enemies cannot target the holder unless it is the only party member (Stealth)")]
    public bool Untargetable = false;
    [Tooltip("Heals the holder for this fraction of damage dealt")]
    [Range(0f, 1f)] public float LifestealPercent = 0f;
    [Tooltip("Max HP bonus while active (1 = +100%); removed when the effect ends (Beast Mode)")]
    public float MaxHPBonusPercent = 0f;
    [Tooltip("Removed when the battle ends (stack buffs like Greed)")]
    public bool ExpiresAfterBattle = false;
}