using System;

// Plain data classes mirroring the JSON files in Assets/MyAssets/ContentDefinitions.
// Enum-like values are stored as strings and validated by the loader/validator
// nothing is silently defaulted. IDs are stable and never change once published.
namespace CasinoDungeon.ContentFactory
{
    [Serializable]
    public class DefBase
    {
        public string id;
        public string displayName;
        // Name of an existing asset to adopt instead of creating a new one (renames keep references)
        public string adoptAssetName;
    }

    [Serializable]
    public class WeaponDef : DefBase
    {
        public int baseDamage;
        public int baseHitCount = 1;
    }

    [Serializable]
    public class ElementDef : DefBase
    {
        public string elementType;            // ElementType enum name
        public string appliedEffectId;        // effect_*, empty = none
        public float appliedEffectChance = 1f;
        public bool appliesEffectToAttacker;
        public string boostedWeaponId;        // weapon_*, empty = none
        public float boostedWeaponDamageMultiplier = 1f;
    }

    [Serializable]
    public class ModifierDef : DefBase
    {
        public float damageMultiplier = 1f;
        public bool isCrit;
        public float critMultiplier = 1.5f;
        public int overrideDamage;
        public int hitCountOverride;
        public float hitDamageMultiplier = 1f;
        public float selfDamagePercent;
        public string selfAppliedEffectId;
        public bool misses;
        public bool isConfusion;
        public bool isHeal;
        public bool oneShot;
        public float lifestealPercent;
        public bool spreads;
        public float spreadDamagePercent = 0.5f;
    }

    [Serializable]
    public class EffectInteractionDef
    {
        public string targetEffectId;
        public string interactionType;        // RemoveCompletely | ReduceOneStack
    }

    [Serializable]
    public class EffectDef : DefBase
    {
        public string category;               // Buff | Debuff
        public string stacking;               // StackDuration | StackCount | RefreshDuration | ReplaceExisting
        public int maxStacks;
        public int durationTurns = 1;
        public bool ticksDamage;
        public int tickDamageAmount;
        public float tickPercentMaxHP;
        public bool escalatingTick;
        public float tickEscalationFactor = 2f;
        public int healPerTurn;
        public float healPercentMaxHP;
        public bool preventsAction;
        public bool taunts;
        public bool blocksIncomingDamage;
        public bool onlyBlocksEnemyAttacks = true;
        public float outgoingDamageMultiplier = 1f;
        public float incomingDamageMultiplier = 1f;
        public float reflectPercent;
        public bool cleansesDebuffsOnApply;
        public bool blocksDebuffs;
        public string[] blockedByEffectIds;
        public bool consumesBlockingEffect;
        public string bonusDamageElement;     // ElementType name or empty
        public float bonusDamageMultiplier = 1f;
        public string chanceBoostElement;
        public float chanceBoostAmount;
        public bool spreadsBonusDamageToSameEffect;
        public float attackPercentPerStack;
        public float defensePercentPerStack;
        public float defenseReductionPercent;
        public bool untargetable;
        public float lifestealPercent;
        public float maxHPBonusPercent;
        public bool expiresAfterBattle;
        public EffectInteractionDef[] interactions;
    }

    [Serializable]
    public class ReelEntryDef
    {
        public string symbolId;               // weapon_* / element_* / modifier_*
        public float weight;
    }

    [Serializable]
    public class ReelDef : DefBase
    {
        public string reelType;               // Weapon | Element | Modifier
        // Templates are never generated, they only supply entries to other reels
        public bool isTemplate;
        // Character that owns this reel, decides its folder (Reels/<Character>)
        public string ownerId;
        // Starts from another reel's entries, own entries then override weights or add symbols
        public string baseReelId;
        public ReelEntryDef[] entries;
    }

    [Serializable]
    public class AffinityDef
    {
        public string element;                // ElementType name
        public float multiplier = 1f;         // GDD chart value: 0, 0.5, 1, 2
    }

    [Serializable]
    public class CharacterDef : DefBase
    {
        public string role;                   // Tank | DPS | Support
        public string description;
        public int maxHP;
        public float damageMultiplier = 1f;   // "base attack" scaling
        public float healMultiplier = 1f;
        public float baseDefense;             // 0.2 = 20% less incoming damage
        public string weaponLockId;           // weapon_*, empty = no lock
        public string weaponReelId;
        public string elementReelId;
        public string modifierReelId;
        public AffinityDef[] damageReceived;
        public string[] passiveIds;           // passive_* ids, empty = none
    }

    [Serializable]
    public class PassiveEffectDef
    {
        public string type;                   // PassiveEffectType enum name
        public string effectId;               // effect_*, for buff/debuff types
        public int durationOverride;          // 0 = the effect's own duration
        public int healAmount;
        public float healPercentMaxHP;
        public string[] randomPoolPassiveIds; // GrantRandomPassive only
        public float percentDamageBonus;      // PercentDamageBonus (1 = +100%)
        public float goldGainPercent;         // GoldGainPercent (0.1 = +10%)
        public int reviveRounds;              // BonePileRevive: full rounds as bones (healPercentMaxHP = HP on return)
        public int formRounds;                // BeastForm: rounds as the beast (effectId = debuff on return)
        public float formHPMultiplier;        // BeastForm: max/current HP multiplier
        public string[] formEffectIds;        // BeastForm: buffs for the whole form
        public ElementEffectDef[] elementTable; // ElementBuffDebuff only
    }

    [Serializable]
    public class ElementEffectDef
    {
        public string element;                // ElementType enum name
        public string buffEffectId;
        public int buffDuration;              // 0 = the effect's own duration
        public string debuffEffectId;
        public int debuffDuration;
    }

    [Serializable]
    public class PassiveDef : DefBase
    {
        public string description;
        public string trigger;                // PassiveTriggerType enum name
        public string requiredElement;        // ElementType name or empty
        public PassiveEffectDef[] effects;
    }

    [Serializable]
    public class SynergyDef : DefBase
    {
        public string weaponId;               // empty = any
        public string elementId;
        public string modifierId;
        public SynergyEffectDef[] effects;
    }

    [Serializable]
    public class SynergyEffectDef
    {
        public string type;                   // SynergyEffectType enum name
        public int flatDamageBonus;
        public float percentDamageBonus;
        public int additionalHits;
        public string effectId;
        public int durationOverride;
        public int healAmount;
        public float percentMaxHP;            // HealSelfPercent / DamageSelfPercent
        public string modifierId;             // GrantModifier
        public int stacks;                    // ExtraElementStacks
        public float amount;                  // ElementChanceBonus / LifestealBonus
        public bool affectsAllEnemies;
    }

    // Categories without a generator yet: IDs and names are still validated
    [Serializable]
    public class StubDef : DefBase { }

    [Serializable] public class WeaponFile { public WeaponDef[] weapons; }
    [Serializable] public class ElementFile { public ElementDef[] elements; }
    [Serializable] public class ModifierFile { public ModifierDef[] modifiers; }
    [Serializable] public class EffectFile { public EffectDef[] effects; }
    [Serializable] public class ReelFile { public ReelDef[] reels; }
    [Serializable] public class CharacterFile { public CharacterDef[] characters; }
    [Serializable] public class SynergyFile { public SynergyDef[] synergies; }
    [Serializable] public class PassiveFile { public PassiveDef[] passives; }
    [Serializable] public class StubFile { public StubDef[] items; }

    [Serializable]
    public class ItemDef : DefBase
    {
        public string description;
        public string effectDescription;      // plain-language effect text for tooltips
        public string conditionText;          // activation requirement, shown as its own tooltip section
        public string rarity;                 // Rarity enum name
        public int maxStack;                  // 0 = unlimited
        public bool togglable = true;         // false = always in the pool, can't be turned off in the Items menu
        public ItemEffectDef[] effects;
    }

    [Serializable]
    public class ItemEffectDef
    {
        public string type;                   // ItemEffectType enum name
        public float value, value2, value3;
        public float chance = 1f;
        public int duration;
        public string effectId;
        public string modifierId;
        public string element;                // ElementType enum name (ElementDamage)
        public string enemyTypeName;          // EnemyType.TypeName (DamageVsEnemyType)
    }

    [Serializable] public class ItemFile { public ItemDef[] items; }
}
